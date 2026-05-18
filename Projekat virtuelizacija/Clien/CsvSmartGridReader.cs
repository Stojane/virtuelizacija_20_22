using Common;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Client
{
    public class CsvSmartGridReader : IDisposable
    {
        private readonly FileStream csvStream;
        private readonly FileStream rejectStream;
        private readonly StreamReader reader;
        private readonly StreamWriter rejectWriter;
        private readonly Dictionary<string, int> headerMap;

        private bool disposed;

        public CsvSmartGridReader(string csvPath, string rejectLogPath)
        {
            if (!File.Exists(csvPath))
            {
                throw new FileNotFoundException("CSV fajl nije pronadjen.", csvPath);
            }

            string rejectDirectory = Path.GetDirectoryName(rejectLogPath);

            if (!string.IsNullOrEmpty(rejectDirectory))
            {
                Directory.CreateDirectory(rejectDirectory);
            }

            csvStream = new FileStream(csvPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            reader = new StreamReader(csvStream);

            rejectStream = new FileStream(rejectLogPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            rejectWriter = new StreamWriter(rejectStream);

            rejectWriter.WriteLine("LineNumber,Reason,RawLine");

            string headerLine = reader.ReadLine();

            if (string.IsNullOrWhiteSpace(headerLine))
            {
                throw new InvalidDataException("CSV fajl nema zaglavlje.");
            }

            headerMap = BuildHeaderMap(headerLine);
            CheckRequiredColumns();
        }

        public List<SmartGridSample> ReadFirstSamples(int maxSamples)
        {
            CheckDisposed();

            List<SmartGridSample> samples = new List<SmartGridSample>();

            string line;
            int lineNumber = 1;

            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;

                SmartGridSample sample;
                string error;

                if (!TryParseLine(line, out sample, out error))
                {
                    WriteReject(lineNumber, error, line);
                    continue;
                }

                if (samples.Count < maxSamples)
                {
                    samples.Add(sample);
                }
                else
                {
                    WriteReject(lineNumber, "Visak redova - salje se samo prvih 100 ispravnih.", line);
                }
            }

            rejectWriter.Flush();

            return samples;
        }

        public void ReadOneLineForDisposeTest()
        {
            CheckDisposed();

            reader.ReadLine();
            rejectWriter.WriteLine("0,\"Dispose test\",\"Simulacija prekida veze usred prenosa\"");
            rejectWriter.Flush();
        }

        private bool TryParseLine(string line, out SmartGridSample sample, out string error)
        {
            sample = null;
            error = null;

            string[] parts = line.Split(',');

            DateTime timestamp;
            double voltage;
            double current;
            double powerUsage;
            double frequency;
            int faultIndicator;

            if (!DateTime.TryParse(GetValue(parts, "Timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out timestamp))
            {
                error = "Timestamp nije ispravan.";
                return false;
            }

            if (!TryParseDouble(parts, "Voltage (V)", out voltage))
            {
                error = "Voltage nije broj.";
                return false;
            }

            if (!TryParseDouble(parts, "Current (A)", out current))
            {
                error = "Current nije broj.";
                return false;
            }

            if (!TryParseDouble(parts, "Power Usage (kW)", out powerUsage))
            {
                error = "Power Usage nije broj.";
                return false;
            }

            if (!TryParseDouble(parts, "Frequency (Hz)", out frequency))
            {
                error = "Frequency nije broj.";
                return false;
            }

            if (!int.TryParse(GetValue(parts, "Fault Indicator"), NumberStyles.Integer, CultureInfo.InvariantCulture, out faultIndicator))
            {
                error = "Fault Indicator nije ceo broj.";
                return false;
            }

            sample = new SmartGridSample
            {
                Timestamp = timestamp,
                Voltage = voltage,
                Current = current,
                PowerUsage = powerUsage,
                Frequency = frequency,
                FaultIndicator = faultIndicator
            };

            return true;
        }

        private bool TryParseDouble(string[] parts, string column, out double value)
        {
            return double.TryParse(GetValue(parts, column), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private string GetValue(string[] parts, string column)
        {
            string key = Normalize(column);

            if (!headerMap.ContainsKey(key))
            {
                throw new InvalidDataException("CSV fajlu nedostaje kolona: " + column);
            }

            int index = headerMap[key];

            if (index >= parts.Length)
            {
                return string.Empty;
            }

            return parts[index].Trim();
        }

        private static Dictionary<string, int> BuildHeaderMap(string headerLine)
        {
            Dictionary<string, int> map = new Dictionary<string, int>();

            string[] headers = headerLine.Split(',');

            for (int i = 0; i < headers.Length; i++)
            {
                string key = Normalize(headers[i]);

                if (!map.ContainsKey(key))
                {
                    map.Add(key, i);
                }
            }

            return map;
        }

        private void CheckRequiredColumns()
        {
            CheckColumn("Timestamp");
            CheckColumn("Voltage (V)");
            CheckColumn("Current (A)");
            CheckColumn("Power Usage (kW)");
            CheckColumn("Frequency (Hz)");
            CheckColumn("Fault Indicator");
        }

        private void CheckColumn(string column)
        {
            if (!headerMap.ContainsKey(Normalize(column)))
            {
                throw new InvalidDataException("Nedostaje kolona u CSV fajlu: " + column);
            }
        }

        private static string Normalize(string value)
        {
            return value.Trim().Replace(" ", "").Replace("_", "").Replace("(", "").Replace(")", "").ToLowerInvariant();
        }

        private void WriteReject(int lineNumber, string reason, string rawLine)
        {
            rejectWriter.WriteLine("{0},\"{1}\",\"{2}\"", lineNumber, reason.Replace("\"", "\"\""), rawLine.Replace("\"", "\"\""));
        }

        private void CheckDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException("CsvSmartGridReader");
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposed)
            {
                return;
            }

            if (disposing)
            {
                if (rejectWriter != null)
                {
                    rejectWriter.Flush();
                    rejectWriter.Dispose();
                }

                if (reader != null)
                {
                    reader.Dispose();
                }

                if (rejectStream != null)
                {
                    rejectStream.Dispose();
                }

                if (csvStream != null)
                {
                    csvStream.Dispose();
                }
            }

            disposed = true;
        }
    }
}