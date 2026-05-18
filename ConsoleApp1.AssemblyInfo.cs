using System.ServiceModel;

namespace Common
{
    [ServiceContract(SessionMode = SessionMode.Allowed)]
    public interface ISmartGridService
    {
        [OperationContract]
        [FaultContract(typeof(DataFormatFault))]
        [FaultContract(typeof(ValidationFault))]
        OperationResponse StartSession(SmartGridSample meta);

        [OperationContract]
        [FaultContract(typeof(DataFormatFault))]
        [FaultContract(typeof(ValidationFault))]
        OperationResponse PushSample(SmartGridSample sample);

        [OperationContract]
        [FaultContract(typeof(ValidationFault))]
        OperationResponse EndSession();
    }
}