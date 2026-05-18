using Common;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.ServiceModel;

namespace Client
{
    class Program
    {
        static void Main(string[] args)
        {
            string datasetPath = ResolvePath(ConfigurationManager.AppSettings["DatasetPath"]);
            string rejectsLogPath = ResolvePath(ConfigurationManager.AppSettings["RejectsLogPath"]);
            string disposeLogPath = ResolvePath(ConfigurationManager.AppSettings["DisposeTestLogPath"]);
            string serviceFaultLogPath = ResolvePath(ConfigurationManager.AppSettings["ServiceFaultLogPath"]);

            try
            {
                Console.WriteLine("CSV dataset: " + datasetPath);
                Console.WriteLine("Reject log: " + rejectsLogPath);

                bool disposeOk = RunDisposeSimulation(datasetPath, disposeLogPath);

                if (disposeOk)
                {
                    Console.WriteLine("Dispose test: OK - reader, writer i stream resursi su zatvoreni.");
                }
                else
                {
                    Console.WriteLine("Dispose test: NIJE OK - neki resurs je ostao otvoren.");
                }

                List<SmartGridSample> samples;

                using (CsvSmartGridReader reader = new CsvSmartGridReader(datasetPath, rejectsLogPath))
                {
                    samples = reader.ReadFirstSamples(100);
                }

                Console.WriteLine("Broj ispravnih uzoraka za slanje: " + samples.Count);

                if (samples.Count == 0)
                {
                    Console.WriteLine("Nema ispravnih podataka za slanje.");
                    Console.ReadLine();
                    return;
                }

                SendSamples(samples, serviceFaultLogPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("GRESKA: " + ex.Message);
            }

            Console.WriteLine("Gotovo. Pritisni ENTER za izlaz.");
            Console.ReadLine();
        }

        private static void SendSamples(List<SmartGridSample> samples, string serviceFaultLogPath)
        {
            ChannelFactory<ISmartGridService> factory = new ChannelFactory<ISmartGridService>("SmartGridService");

            ISmartGridService proxy = factory.CreateChannel();

            IClientChannel channel = (IClientChannel)proxy;

            try
            {
                Console.WriteLine("Sekvencijalni prenos: klijent salje po jedan red.");

                OperationResponse startResponse = proxy.StartSession(samples[0]);
                PrintResponse("StartSession", startResponse);

                for (int i = 0; i < samples.Count; i++)
                {
                    OperationResponse response = proxy.PushSample(samples[i]);
                    PrintResponse("PushSample " + (i + 1), response);
                }

                OperationResponse endResponse = proxy.EndSession();
                PrintResponse("EndSession", endResponse);

                channel.Close();
                factory.Close();
            }
            catch (FaultException<DataFormatFault> ex)
            {
                LogServiceFault(serviceFaultLogPath, "DataFormatFault", ex.Detail.Message);
                Console.WriteLine("DataFormatFault: " + ex.Detail.Message);

                channel.Abort();
                factory.Abort();
            }
            catch (FaultException<ValidationFault> ex)
            {
                LogServiceFault(serviceFaultLogPath, "ValidationFault", ex.Detail.Message);
                Console.WriteLine("ValidationFault: " + ex.Detail.Message);

                channel.Abort();
                factory.Abort();
            }
            catch (CommunicationException ex)
            {
                LogServiceFault(serviceFaultLogPath, "CommunicationException", ex.Message);
                Console.WriteLine("CommunicationException: " + ex.Message);

                channel.Abort();
                factory.Abort();
            }
            catch (TimeoutException ex)
            {
                LogServiceFault(serviceFaultLogPath, "TimeoutException", ex.Message);
                Console.WriteLine("TimeoutException: " + ex.Message);

                channel.Abort();
                factory.Abort();
            }
        }

        private static void PrintResponse(string operation, OperationResponse response)
        {
            Console.WriteLine("{0}: ACK={1}, Status={2}, Message={3}", operation, response.Ack, response.Status, response.Message);
        }

        private static bool RunDisposeSimulation(string datasetPath, string disposeLogPath)
        {
            try
            {
                using (CsvSmartGridReader reader = new CsvSmartGridReader(datasetPath, disposeLogPath))
                {
                    reader.ReadOneLineForDisposeTest();

                    throw new InvalidOperationException("Simulacija prekida veze usred prenosa.");
                }
            }
            catch (InvalidOperationException)
            {
                Console.WriteLine("Simuliran je prekid veze usred prenosa.");
            }

            bool csvClosed = CanOpenFileExclusive(datasetPath, FileAccess.Read);
            bool logClosed = CanOpenFileExclusive(disposeLogPath, FileAccess.ReadWrite);

            return csvClosed && logClosed;
        }

        private static bool CanOpenFileExclusive(string path, FileAccess access)
        {
            try
            {
                using (FileStream stream = File.Open(path, FileMode.Open, access, FileShare.None))
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void LogServiceFault(string path, string type, string message)
        {
            string directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.AppendAllText(path, DateTime.Now.ToString("s") + "," + type + "," + message + Environment.NewLine);
        }

        private static string ResolvePath(string path)
        {
            if (Path.IsPathRooted(path))
            {
                return path;
            }

            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path));
        }
    }
}