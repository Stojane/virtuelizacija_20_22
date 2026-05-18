using Common;
using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.ServiceModel;

namespace Service
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class SmartGridService : ISmartGridService, IDisposable
    {
        public delegate void SmartGridEventHandler(string message);

        public event SmartGridEventHandler OnTransferStarted;
        public event SmartGridEventHandler OnSampleReceived;
        public event SmartGridEventHandler OnTransferCompleted;
        public event SmartGridEventHandler OnWarningRaised;

        private bool sessionStarted;
        private int receivedSamples;

        private readonly double voltageThreshold;
        private readonly double currentThreshold;
        private readonly double averageDeviationPercent;
        private readonly string serverStoragePath;

        private FileStream measurementStream;
        private FileStream rejectStream;
        private StreamWriter measurementWriter;
        private StreamWriter rejectWriter;

        private SmartGridSample previousSample;
        private double currentSum;
        private int currentCount;

        public SmartGridService()
        {
            voltageThreshold = ReadDoubleSetting("V_threshold", 10.0);
            currentThreshold = ReadDoubleSetting("I_threshold", 5.0);
            averageDeviationPercent = ReadDoubleSetting("AverageDeviationPercent", 25.0);
            serverStoragePath = ResolvePath(ConfigurationManager.AppSettings["ServerStoragePath"]);

            OnTransferStarted += WriteEvent;
            OnSampleReceived += WriteEvent;
            OnTransferCompleted += WriteEvent;
            OnWarningRaised += WriteEvent;
        }

        public OperationResponse StartSession(SmartGridSample meta)
        {
            ValidateSample(meta);

            if (sessionStarted)
            {
                return OperationResponse.NotOk("Sesija je vec pokrenuta.", TransferStatus.IN_PROGRESS);
            }

            OpenSessionFiles();

            sessionStarted = true;
            receivedSamples = 0;
            previousSample = null;
            currentSum = 0;
            currentCount = 0;

            Raise(OnTransferStarted, "OnTransferStarted: prenos u toku...");

            return OperationResponse.Ok("ACK - sesija je pokrenuta.", TransferStatus.IN_PROGRESS);
        }

        public OperationResponse PushSample(SmartGridSample sample)
        {
            if (!sessionStarted)
            {
                throw CreateValidationFault("PushSample nije dozvoljen pre StartSession poruke.");
            }

            try
            {
                ValidateSample(sample);
            }
            catch (FaultException<DataFormatFault> ex)
            {
                WriteReject(sample, ex.Detail.Message);
                return OperationResponse.NotOk("NACK - uzorak odbacen: " + ex.Detail.Message, TransferStatus.IN_PROGRESS);
            }
            catch (FaultException<ValidationFault> ex)
            {
                WriteReject(sample, ex.Detail.Message);
                return OperationResponse.NotOk("NACK - uzorak odbacen: " + ex.Detail.Message, TransferStatus.IN_PROGRESS);
            }

            receivedSamples++;
            WriteMeasurement(sample);
            AnalyzeSample(sample);

            Raise(OnSampleReceived, string.Format("OnSampleReceived: prenos u toku... primljen uzorak #{0}", receivedSamples));

            return OperationResponse.Ok("ACK - uzorak je primljen.", TransferStatus.IN_PROGRESS);
        }

        public OperationResponse EndSession()
        {
            if (!sessionStarted)
            {
                throw CreateValidationFault("EndSession nije dozvoljen pre StartSession poruke.");
            }

            sessionStarted = false;

            Console.WriteLine("EndSession: primljeno uzoraka = {0}", receivedSamples);
            Raise(OnTransferCompleted, "OnTransferCompleted: zavrsen prenos");

            CloseSessionFiles();

            return OperationResponse.Ok("ACK - sesija je zavrsena.", TransferStatus.COMPLETED);
        }

        private void OpenSessionFiles()
        {
            string sessionFolder = Path.Combine(serverStoragePath, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(sessionFolder);

            string measurementsPath = Path.Combine(sessionFolder, "measurements_session.csv");
            string rejectsPath = Path.Combine(sessionFolder, "rejects.csv");

            measurementStream = new FileStream(measurementsPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            measurementWriter = new StreamWriter(measurementStream);
            measurementWriter.WriteLine("Timestamp,Voltage,Current,PowerUsage,FaultIndicator,Frequency");

            rejectStream = new FileStream(rejectsPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            rejectWriter = new StreamWriter(rejectStream);
            rejectWriter.WriteLine("Reason,RawSample");
        }

        private void WriteMeasurement(SmartGridSample sample)
        {
            measurementWriter.WriteLine(SampleToCsvLine(sample));
            measurementWriter.Flush();
        }

        private void WriteReject(SmartGridSample sample, string reason)
        {
            if (rejectWriter == null)
            {
                return;
            }

            rejectWriter.WriteLine(CsvEscape(reason) + "," + CsvEscape(SampleToCsvLine(sample)));
            rejectWriter.Flush();
        }

        private void AnalyzeSample(SmartGridSample sample)
        {
            if (previousSample != null)
            {
                double deltaV = sample.Voltage - previousSample.Voltage;
                if (Math.Abs(deltaV) > voltageThreshold)
                {
                    string smerV;
                    if (deltaV > 0)
                        smerV = "iznad ocekivanog";
                    else
                        smerV = "ispod ocekivanog";

                    Raise(OnWarningRaised, string.Format(CultureInfo.InvariantCulture, "VoltageSpike: DeltaV={0:F2}, smer={1}", deltaV, smerV));
                }

                double deltaI = sample.Current - previousSample.Current;
                if (Math.Abs(deltaI) > currentThreshold)
                {
                    string smerI;
                    if (deltaI > 0)
                        smerI = "iznad ocekivanog";
                    else
                        smerI = "ispod ocekivanog";

                    Raise(OnWarningRaised, string.Format(CultureInfo.InvariantCulture, "CurrentSpike: DeltaI={0:F2}, smer={1}", deltaI, smerI));
                }
            }

            if (currentCount > 0)
            {
                double currentMean = currentSum / currentCount;
                double deviation = averageDeviationPercent / 100.0;
                double lower = currentMean * (1.0 - deviation);
                double upper = currentMean * (1.0 + deviation);

                if (sample.Current < lower || sample.Current > upper)
                {
                    string smerOut;
                    if (sample.Current > upper)
                        smerOut = "iznad ocekivane vrednosti";
                    else
                        smerOut = "ispod ocekivane vrednosti";

                    Raise(OnWarningRaised, string.Format(CultureInfo.InvariantCulture, "OutOfBandWarning: Current={0:F2}, Imean={1:F2}, smer={2}", sample.Current, currentMean, smerOut));
                }
            }

            currentSum += sample.Current;
            currentCount++;
            previousSample = sample;
        }

        private static void ValidateSample(SmartGridSample sample)
        {
            if (sample == null)
            {
                throw CreateDataFormatFault("Poruka nema telo.");
            }

            if (sample.Timestamp == DateTime.MinValue)
            {
                throw CreateDataFormatFault("Timestamp je obavezno polje.");
            }

            if (sample.Voltage < 0)
            {
                throw CreateValidationFault("Voltage mora biti >= 0.");
            }

            if (sample.Current < 0)
            {
                throw CreateValidationFault("Current mora biti >= 0.");
            }

            if (sample.PowerUsage < 0)
            {
                throw CreateValidationFault("PowerUsage mora biti >= 0.");
            }

            if (sample.Frequency <= 0)
            {
                throw CreateValidationFault("Frequency mora biti > 0.");
            }

            if (sample.FaultIndicator < 0 || sample.FaultIndicator > 2)
            {
                throw CreateValidationFault("FaultIndicator mora biti 0, 1 ili 2.");
            }
        }

        private static string SampleToCsvLine(SmartGridSample sample)
        {
            if (sample == null)
            {
                return string.Empty;
            }

            return string.Format(CultureInfo.InvariantCulture, "{0:O},{1},{2},{3},{4},{5}", sample.Timestamp, sample.Voltage, sample.Current, sample.PowerUsage, sample.FaultIndicator, sample.Frequency);
        }

        private static string CsvEscape(string value)
        {
            if (value == null)
            {
                value = string.Empty;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static FaultException<DataFormatFault> CreateDataFormatFault(string message)
        {
            return new FaultException<DataFormatFault>(new DataFormatFault(message), new FaultReason(message));
        }

        private static FaultException<ValidationFault> CreateValidationFault(string message)
        {
            return new FaultException<ValidationFault>(new ValidationFault(message), new FaultReason(message));
        }

        private static double ReadDoubleSetting(string key, double defaultValue)
        {
            string value = ConfigurationManager.AppSettings[key];

            double result;

            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
            {
                return result;
            }

            return defaultValue;
        }

        private static string ResolvePath(string path)
        {
            if (Path.IsPathRooted(path))
            {
                return path;
            }

            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path));
        }

        private void Raise(SmartGridEventHandler handler, string message)
        {
            if (handler != null)
            {
                handler(message);
            }
        }

        private void WriteEvent(string message)
        {
            Console.WriteLine(message);
        }

        private void CloseSessionFiles()
        {
            if (measurementWriter != null)
            {
                measurementWriter.Flush();
                measurementWriter.Dispose();
                measurementWriter = null;
            }

            if (rejectWriter != null)
            {
                rejectWriter.Flush();
                rejectWriter.Dispose();
                rejectWriter = null;
            }

            if (measurementStream != null)
            {
                measurementStream.Dispose();
                measurementStream = null;
            }

            if (rejectStream != null)
            {
                rejectStream.Dispose();
                rejectStream = null;
            }
        }

        public void Dispose()
        {
            CloseSessionFiles();
        }
    }
}