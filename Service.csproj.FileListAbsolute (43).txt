using System.Runtime.Serialization;

namespace Common
{
    [DataContract]
    public enum TransferStatus
    {
        [EnumMember]
        IN_PROGRESS = 0,

        [EnumMember]
        COMPLETED = 1
    }

    [DataContract]
    public class OperationResponse
    {
        [DataMember]
        public bool Ack { get; set; }

        [DataMember]
        public string Message { get; set; }

        [DataMember]
        public TransferStatus Status { get; set; }

        public static OperationResponse Ok(string message, TransferStatus status)
        {
            return new OperationResponse
            {
                Ack = true,
                Message = message,
                Status = status
            };
        }

        public static OperationResponse NotOk(string message, TransferStatus status)
        {
            return new OperationResponse
            {
                Ack = false,
                Message = message,
                Status = status
            };
        }
    }
}