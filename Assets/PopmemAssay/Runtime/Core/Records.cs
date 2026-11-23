using System;
using System.Collections.Generic;

namespace Popmem.Domain
{
    // Plain serializable records. The application owns mutable copies; caller snapshots are defensive copies.
    // Numeric suffixes state units. No Unity instance ID, vendor type or wall time is a seed input.
    public enum TravelDirection { AtoB = 0, BtoA = 1 }
    public enum RunMode { Normal = 0, Challenge = 1, DrivingSchool = 2, Fsd = 3, Passive = 4 }
    public enum AppPhase { Launch = 0, SceneLoading = 1, Ready = 2, Driving = 3, Report = 4,
        Assay = 5, Recovery = 6, Complete = 7, Aborted = 8, Error = 9, Paused = 10 }
    public enum CallStatus { Planned = 0, Eligible = 1, Started = 2, Completed = 3,
        Deferred = 4, Failed = 5, Cancelled = 6, Interrupted = 7 }
    public enum ContextFunction { Step = 0, Linear = 1, Sigmoid1090 = 2, Unsupported = 99 }
    public enum ClockDomain { RouteMetres = 0, SimulationSeconds = 1 }
    public enum RightOfWay { AllRed = 0, Player = 1, Actor = 2 }
    public enum OutboxStatus { Pending = 0, Sending = 1, Acknowledged = 2 }
    public enum CapabilityStatus { Available = 0, Unsupported = 1, Failed = 2, Cancelled = 3 }

    [Serializable] public sealed class PoseRecord
    {
        public double x_m, y_m, z_m, yaw_deg;
        public PoseRecord() { }
        public PoseRecord(double x, double y, double z, double yaw = 0) { x_m=x; y_m=y; z_m=z; yaw_deg=yaw; }
    }
    [Serializable] public sealed class ManifestRef
    {
        public string id = "", sha256 = "", kind = "";
        public ManifestRef() { }
        public ManifestRef(string id, string hash, string kind) { this.id=id; sha256=hash; this.kind=kind; }
    }
    [Serializable] public sealed class RouteNode { public string id=""; public PoseRecord pose = new PoseRecord(); }
    [Serializable] public sealed class RouteEdge
    {
        public string id="", from="", to="", surface="asphalt-qa";
        public bool prescribed;
        public double canonical_start_s_m, canonical_end_s_m, length_m, speed_limit_mps=8;
    }
    [Serializable] public sealed class PriorRecord
    {
        public string id="";
        public string[] class_ids = Array.Empty<string>();
        public double[] probabilities = Array.Empty<double>();
        public string encounter_model="fixed-candidates-v1", encounter_units="candidates-per-drive";
        public int candidate_count=6;
    }
    [Serializable] public sealed class ZoneRecord
    {
        public string id="", class_id="", prior_id="", spatial_reference="canonical-route-metres";
        public double start_s_m, end_s_m;
        public string[] passage_ids=Array.Empty<string>();
    }
    [Serializable] public sealed class ContextDefinition
    {
        public string id="", dimension="class-mixture", a_zone="", b_zone="", adapter_id="fixture-context-v1";
        public double a=0, b=1, midpoint, width;
        public ContextFunction function=ContextFunction.Linear;
        public ClockDomain clock=ClockDomain.RouteMetres;
        public string width_units="m", width_definition="full-linear-ramp";
    }
    [Serializable] public sealed class SiteRecord
    {
        public string id=""; public double s_m; public PoseRecord pose=new PoseRecord();
    }
    [Serializable] public sealed class WorldManifest
    {
        public int schema_version=1;
        public string world_id="compact-world-v1", world_version="1", scene_ref="Assets/Popmem/Samples/Fixture/Scenes/Fixture.unity";
        public string scene_sha256="", route_id="route-ab", catalogue_version="placeholder-catalogue-v1";
        public string envelope_version="appearance-envelope-qa-v1", load_metadata="fixed-authored-native-fixture;not-procedural";
        public double route_length_m=120;
        public TravelDirection canonical_direction=TravelDirection.AtoB;
        public RouteNode[] nodes=Array.Empty<RouteNode>();
        public RouteEdge[] edges=Array.Empty<RouteEdge>();
        public string[] prescribed_edges=Array.Empty<string>();
        public ZoneRecord[] zones=Array.Empty<ZoneRecord>();
        public ContextDefinition[] passages=Array.Empty<ContextDefinition>();
        public PriorRecord[] priors=Array.Empty<PriorRecord>();
        public SiteRecord[] object_sites=Array.Empty<SiteRecord>(), event_sites=Array.Empty<SiteRecord>(), checkpoints=Array.Empty<SiteRecord>();
        public string[] controls=Array.Empty<string>();
    }
    [Serializable] public sealed class ZoneFactor
    { public string zone_id=""; public double traffic=1, activity=1; }
    [Serializable] public sealed class DayManifest
    {
        public int schema_version=1, study_day_ordinal=1;
        public string day_id="day-001", world_id="compact-world-v1", time_label="daylight-qa", context_label="clear-qa", day_root="";
        public double global_traffic_factor=1, global_activity_factor=1;
        public ZoneFactor[] zone_factors=Array.Empty<ZoneFactor>();
        public string[] distribution_ids=Array.Empty<string>();
    }
    [Serializable] public sealed class SeedEntry { public string name="", key=""; public double draw; }
    [Serializable] public sealed class ObjectCall
    {
        public string call_id="", class_id="", identity_id="", catalogue_version="", envelope_version="", source_prior="";
        public double appearance_u, appearance_v, behaviour_draw, trigger_min_s_m, trigger_max_s_m, source_coordinate_s_m;
        public string[] source_prior_ids=Array.Empty<string>();
        public double[] source_zone_weights=Array.Empty<double>();
        public PoseRecord pose=new PoseRecord();
        public string behaviour="stationary-roadside-qa", class_key="", identity_root="", u_key="", v_key="", behaviour_key="";
        public double[] realized_prior=Array.Empty<double>();
        public string[] prior_class_ids=Array.Empty<string>();
    }
    [Serializable] public sealed class EventCall
    {
        public string call_id="", actor_identity_id="", event_class="roadside", variant="pulse", site_id="", event_key="";
        public double min_s_m, max_s_m, expected_duration_s=3, period_s=1, amplitude=0.10;
        public string[] preconditions=new[] {"on-prescribed-route"};
        public string persistence_ref="", safety_policy="visual-child-only-v1", exposure_policy="potential-exposure-qa-v1";
    }
    [Serializable] public sealed class SignalPlan
    {
        public string signal_id="control-00", phase_policy="fixed-mutual-exclusion-qa-v1", signal_key="";
        public ClockDomain clock=ClockDomain.SimulationSeconds;
        public double s_m=60, actor_go_s=4, player_go_s=4, clearance_s=1, phase_offset_s=0;
        public string intended_arrival_condition="none;cycle-is-not-rewritten";
    }
    [Serializable] public sealed class DriveContent
    {
        public int schema_version=1;
        public string seed_schema=SeedDerivation.Version, base_drive="", day_id="", session_id="", content_slot="";
        public ManifestRef world=new ManifestRef(), day=new ManifestRef();
        public TravelDirection direction;
        public ObjectCall[] objects=Array.Empty<ObjectCall>();
        public EventCall[] events=Array.Empty<EventCall>();
        public SignalPlan[] signals=Array.Empty<SignalPlan>();
        public SeedEntry[] seed_ledger=Array.Empty<SeedEntry>();
    }
    [Serializable] public sealed class ModeOverlay
    {
        public string overlay_id="normal-qa-v1", mode_key="", scoring_policy="fare-tip-qa-v1";
        public RunMode mode;
        public string[] authorized_changes=new[] { "scoring_policy", "input_capability" };
    }
    [Serializable] public sealed class DriveManifest
    {
        public int schema_version=1;
        public string run_id="", content_id="";
        public DriveContent content=new DriveContent();
        public ModeOverlay overlay=new ModeOverlay();
    }
    [Serializable] public sealed class ProbeManifest
    {
        public int schema_version=1;
        public string assay_id="assay-1", prompt_version="assay-1-v1", response_policy="text-sequential-confirm-blank-v1", history_version="history-v1";
        public string[] prompts=Array.Empty<string>(), target_refs=Array.Empty<string>();
    }
    [Serializable] public sealed class ResponseRecord
    {
        public string response_id="", run_id="", prompt_version="assay-1-v1", capture_type="text", final_text="", draft_text="";
        public int prompt_index;
        public bool displayed, has_first_input, submitted, blank_confirmed;
        public string onset_utc="", first_input_utc="", submitted_utc="", onset_segment="", first_input_segment="", submission_segment="";
        public double onset_elapsed_s, first_input_elapsed_s, submitted_elapsed_s;
    }
    [Serializable] public sealed class ClockSnapshot
    { public double run_elapsed_s, simulation_s; public string utc=""; public string domain="run-monotonic-accumulated;restart-origin-reset"; }
    [Serializable] public sealed class ObjectInstanceManifest
    {
        public int schema_version=1;
        public string instance_id="", run_id="", segment_id="";
        public ObjectCall planned=new ObjectCall();
    }
    [Serializable] public sealed class EventInstanceManifest
    {
        public int schema_version=1;
        public string instance_id="",run_id="",segment_id="";
        public EventCall planned=new EventCall();
        public PoseRecord pose=new PoseRecord();
    }
    [Serializable] public sealed class CallExecution
    {
        public string call_id="", instance_id="", reason="", started_segment="";
        public CallStatus status=CallStatus.Planned;
        public double started_simulation_s, completed_simulation_s;
    }
    [Serializable] public sealed class ExposureRecord
    {
        public string call_id="", instance_id="", policy="potential-exposure-qa-v1";
        public bool planned=true, instantiated, potentially_visible, criterion_eligible;
        public double potential_duration_s, closest_distance_m=1000000;
        public string occlusion_evidence="not-measured", interpretation="not-attention-or-memory";
    }
    [Serializable] public sealed class SignalExecution
    {
        public string signal_id="control-00";
        public bool arrived, stopped, crossed;
        public double arrival_simulation_s, wait_s, crossing_simulation_s;
        public RightOfWay crossing_right_of_way;
    }
    [Serializable] public sealed class IncidentRecord
    { public string incident_id="", category="", source="synthetic-qa", cue_id="", reason=""; public double elapsed_s; }
    [Serializable] public sealed class ScorePolicy
    {
        public string id="fare-tip-qa-v1";
        public int fare_cents=5000, initial_tip_cents=10000, maximum_tip_cents=10000;
        public int stop_violation_cents=1000, speeding_cents=1500, collision_cents=2500, requested_gps_cents=1000;
    }
    [Serializable] public sealed class ScoreReport
    { public string policy_id="", run_id=""; public int fare_cents, tip_cents, total_cents; public bool successful; public RunMode mode; }
    [Serializable] public sealed class EarningEntry
    { public string run_id="", study_session_key="", content_id=""; public int amount_cents; }
    [Serializable] public sealed class SessionHistory
    {
        public string run_id="", day_id="", session_id="", content_id="", outcome="";
        public RunMode mode; public bool counts_as_study_session;
    }
    [Serializable] public sealed class PersistentEventState
    { public string identity_id="construction-qa", event_class="construction"; public int last_day_ordinal, stage; }
    [Serializable] public sealed class StudyDayRecord
    { public string day_id="",world_id="",day_sha256=""; public int study_day_ordinal; }
    [Serializable] public sealed class LaunchRecord
    {
        public int schema_version=1,study_day_ordinal;
        public string run_id="",segment_id="",utc="",day_id="",session_id="",content_slot="",resolved_precedence="",override_reason="",resolution="";
        public string[] explicit_override_fields=Array.Empty<string>();
        public RunMode mode;public TravelDirection direction;public bool dummy_qa=true,test_driver;
    }
    [Serializable] public sealed class ParticipantState
    {
        public int schema_version=1, alias_nonce;
        public string participant_key="", display_code="", alias="", identity_kind="DUMMY-NOT-AUTHENTICATION";
        public List<EarningEntry> earnings=new List<EarningEntry>();
        public List<string> completed_run_ids=new List<string>(), completed_study_sessions=new List<string>();
        public List<SessionHistory> history=new List<SessionHistory>();
        public List<StudyDayRecord> days=new List<StudyDayRecord>();
        public bool challenge_unlocked;
        public string last_checkpoint_ref="profile-journal";
        public PersistentEventState construction=new PersistentEventState();
    }
    [Serializable] public sealed class AuditRecord
    { public string kind="", reason="", channel="diagnostic", cue_id="", utc="", run_id="", segment_id=""; public long sequence; public double elapsed_s; }
    [Serializable] public sealed class CheckpointState
    {
        public int schema_version=1, segment_number=1, probe_index;
        public string run_id="", segment_id="", edge_id="", telemetry_segment="", override_reason="";
        public AppPhase phase=AppPhase.Ready, resume_phase=AppPhase.Driving;
        public ManifestRef world=new ManifestRef(), day=new ManifestRef(), drive=new ManifestRef(), probe;
        public PoseRecord safe_pose=new PoseRecord(), actual_pose=new PoseRecord();
        public double planned_s_m, safe_s_m, actual_s_m, travel_progress;
        public long next_sequence;
        public ClockSnapshot clock=new ClockSnapshot();
        public List<CallExecution> calls=new List<CallExecution>();
        public List<ObjectInstanceManifest> instances=new List<ObjectInstanceManifest>();
        public List<EventInstanceManifest> event_instances=new List<EventInstanceManifest>();
        public List<ExposureRecord> exposures=new List<ExposureRecord>();
        public List<IncidentRecord> incidents=new List<IncidentRecord>();
        public List<ResponseRecord> responses=new List<ResponseRecord>();
        public List<AuditRecord> audit=new List<AuditRecord>();
        public List<ManifestRef> telemetry_chunks=new List<ManifestRef>();
        public PersistentEventState persistent_event_state=new PersistentEventState();
        public SignalExecution signal=new SignalExecution();
        public ScoreReport report;
        public bool is_qa_rerun;
    }
    [Serializable] public sealed class OutboxAttempt
    { public int ordinal; public string started_utc="", completed_utc="", result="sending"; public bool simulated=true; }
    [Serializable] public sealed class OutboxItem
    {
        public string payload_id="", payload_sha256="";
        public ManifestRef payload=new ManifestRef();
        public OutboxStatus state=OutboxStatus.Pending;
        public List<OutboxAttempt> attempts=new List<OutboxAttempt>();
        public TransportReceipt receipt;
    }
    [Serializable] public sealed class TransportReceipt
    { public string payload_id="", payload_sha256="", receipt_id="", status=""; public bool simulated=true; }
    [Serializable] public sealed class ProfileJournal
    {
        public int schema_version=1;
        public long revision;
        public ParticipantState participant=new ParticipantState();
        public CheckpointState checkpoint;
        public List<OutboxItem> outbox=new List<OutboxItem>();
        public List<LaunchRecord> launch_history=new List<LaunchRecord>();
    }
    [Serializable] public sealed class ResultPayload
    {
        public int schema_version=1; public bool dummy_qa=true;
        public string payload_id="", participant_key="", run_id="", content_id="";
        public CheckpointState checkpoint=new CheckpointState();
        public ManifestRef probe=new ManifestRef();
    }
    [Serializable] public sealed class DriverRequest
    { public double throttle, brake, steer; public bool user_requested_gps, mandatory_rescue; }
    [Serializable] public sealed class VehicleSample
    {
        public PoseRecord pose=new PoseRecord(); public double speed_mps;
        public DriverRequest requested=new DriverRequest();
        public string applied_assist="none;dummy-kinematic-mover";
    }
    [Serializable] public sealed class RoutePosition
    {
        public string route_id="route-ab", edge_id=""; public double s_m, u, lateral_m, travel_progress;
        public bool on_route, recovery; public PoseRecord projected_pose=new PoseRecord();
    }
    [Serializable] public sealed class TelemetryRow
    {
        public string run_id="", segment_id="", utc="", content_id="", phase="";
        public long sequence; public double elapsed_s, simulation_s, planned_s_m;
        public VehicleSample vehicle=new VehicleSample(); public RoutePosition route=new RoutePosition();
        public double[] zone_weights=Array.Empty<double>(); public int skipped_samples, dropped_samples;
    }
    [Serializable] public sealed class TelemetryChunk
    { public int schema_version=1; public string clock_domain="monotonic-sampled-5Hz", buffer_policy="25-rows-synchronous-flush-stop-on-failure;missed-intervals-counted"; public TelemetryRow[] rows=Array.Empty<TelemetryRow>(); }
}
