using System;
using System.Runtime.Serialization;

namespace Common
{
    [DataContract]
    public class SmartGridSample
    {
        [DataMember]
        public DateTime Timestamp { get; set; }

        [DataMember]
        public double Voltage { get; set; }

        [DataMember]
        public double Current { get; set; }

        [DataMember]
        public double PowerUsage { get; set; }

        [DataMember]
        public int FaultIndicator { get; set; }

        [DataMember]
        public double Frequency { get; set; }

        public override string ToString()
        {
            return string.Format("{0:yyyy-MM-dd HH:mm:ss}, V={1}, I={2}, P={3}, Fault={4}, F={5}", Timestamp, Voltage, Current, PowerUsage, FaultIndicator, Frequency);
        }
    }
}