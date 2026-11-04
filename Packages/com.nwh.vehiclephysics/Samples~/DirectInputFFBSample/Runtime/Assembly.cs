// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

// Only reached once com.directinput.unity is present, so the version is the open question.
// AcquireExternalFfbWriter and ExternalFfbWriterLease do not exist before 1.2.0.
#if NWH_DIRECTINPUT && !NWH_DIRECTINPUT_1_2_0
#error Direct Input FFB Sample needs Unity-DirectInput 1.2.0 or newer. Update it in Package Manager via Add package from git URL, using https://github.com/arescec/Unity-DirectInput-NVP2.git#v1.2.1
#endif
