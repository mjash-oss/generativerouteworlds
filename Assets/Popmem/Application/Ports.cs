using System;
using Popmem.Domain;

namespace Popmem.Application
{
    public interface IClock { double MonotonicSeconds { get; } DateTimeOffset UtcNow { get; } }
    public interface IIdentityResolver { ParticipantState ResolveDummy(string fictitiousId); }
    public sealed class DevelopmentIdentityResolver : IIdentityResolver
    { public ParticipantState ResolveDummy(string fictitiousId) { return DummyIdentity.Resolve(fictitiousId); } }
    public interface IStateStore : IDisposable
    {
        bool Exists(string key);
        T Read<T>(string key);
        void Write<T>(string key,T value,bool immutable=false);
    }
    public interface IDataTransport
    { TransportReceipt Send(string payloadId,string hash,string canonicalPayload); }
    public interface IDriverInput : IDisposable
    { void SetEnabled(bool enabled); DriverRequest Read(); }
    public interface IVehicleController
    { VehicleSample Measure(); void Step(DriverRequest requested,double dtSeconds); void RestoreSafePose(PoseRecord pose); }
    public interface IResponseCapture
    {
        ResponseRecord CurrentResponse();
        void SaveDraft(string text);
        bool SubmitResponse(string text,bool confirmBlank);
    }
    public interface IEventExecutor : IDisposable
    {
        CapabilityStatus Capability(EventCall call);
        CapabilityStatus Start(EventCall call,PoseRecord site);
        void Tick(double simulationSeconds);
        void Cancel(string callId,string reason);
    }
    public sealed class UnsupportedTransport : IDataTransport
    {
        public TransportReceipt Send(string payloadId,string hash,string canonicalPayload)
        { throw new ContractException("unsupported-capability","Best HTTP not installed/bound; no request attempted"); }
    }
    public sealed class UnsupportedVehicle : IVehicleController
    {
        public VehicleSample Measure() { throw new ContractException("unsupported-capability","NWH adapter is not bound"); }
        public void Step(DriverRequest requested,double dtSeconds) { throw new ContractException("unsupported-capability","NWH adapter is not bound"); }
        public void RestoreSafePose(PoseRecord pose) { throw new ContractException("unsupported-capability","NWH adapter is not bound"); }
    }
    public sealed class ConstructionStubExecutor
    {
        public PersistentEventState Observe(PersistentEventState previous,int explicitDayOrdinal)
        { return HistoryReducer.Advance(previous,explicitDayOrdinal); }
        public CapabilityStatus Render() { return CapabilityStatus.Unsupported; }
    }
}
