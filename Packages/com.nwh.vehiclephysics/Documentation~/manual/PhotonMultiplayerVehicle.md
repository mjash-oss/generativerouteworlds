# Photon Multiplayer Vehicle

Networks vehicles via Photon Unity Networking 2, for both dedicated server and host+client setups. Physics simulation runs on the PhotonView owner.

## Setup

The minimum supported Photon version is **PUN 2.0**. The sample supports later PUN 2 releases,
including versions before 2.22. Ownership changes are detected
by polling `PhotonView.IsMine`, so the 2.22-only controller-change interface is not required.

Requires components:
- `PhotonView`
- `PhotonRigidbodyView`
- `PhotonTransformView`
- `VehicleController`

Keep `PhotonMultiplayerVehicle` as the **final** entry in the PhotonView's Observed Components list.
The version-tolerant optional payload suffix is safe only in that position. Keep the order of the
preceding observed components identical on every peer.

## Properties

- **sendRate** (int, default 12) - obsolete serialized/API compatibility field; ignored at runtime
- **serializationRate** (int, default 12) - obsolete serialized/API compatibility field; ignored at runtime

Configure `PhotonNetwork.SendRate` and `PhotonNetwork.SerializationRate` once in the application's
network bootstrap. A vehicle component must not change these process-wide settings.

## Synchronized State

The following vehicle state is replicated:
- Input: steering, throttle, service brakes, clutch, handbrake
- Shift commands: shiftInto, shiftUp, shiftDown
- Engine: engineStartStop, engineAngularVelocity
- Actions: horn, trailerAttachDetach, cruiseControl, boost, flipOver
- Lighting: lightState

Remote clients receive validated input values (clamped to safe ranges).

The first 15 positional values remain the Beta 2 wire prefix. Service brakes and a payload version
are optional appended values. A Beta 2 sender therefore produces zero service-brake input on a 14.3
receiver, and the unversioned 16-field 14.2 payload is also accepted. A 14.3 sender can talk to an
older receiver when this component is final because the older receiver ignores the suffix. Matching
builds are still recommended, and changing the common prefix or observed-component order is not
wire-compatible.

## See Also

[Photon Unity Networking 2 setup guide](Multiplayer.md#multiplayer-pun2)
