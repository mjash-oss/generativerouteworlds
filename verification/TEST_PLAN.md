# Pre-implementation test plan and oracle provenance

Frozen oracle inputs are committed before implementation. Expected values must
never be refreshed by a test command. A fixture change is a reviewed contract
change, with an explicit reason and new version, not an automated repair.

- `SharedRequired` / requirement IDs `G01`–`G24`: directly transcribed guide-v4
  requirements (page/section mapping in traceability). These are newly authored
  tests, NOT the missing original student suite and not independently approved.
- `AstraAdded`: adversarial, metamorphic, failure and integration extensions.
- Every NUnit test carries `Property("Oracle", ...)` and `Property("Requirement", ...)`.
- Golden seed bytes are computed independently using Python hashlib/struct. NUnit
  compares C# public output to the committed constants, never to a second call to
  the same C# implementation.
- Categorical thresholds: half-open bins; draw 0 belongs to first nonzero bin;
  exact cumulative boundary belongs to the following nonzero bin. Last-bin
  rounding accepts normalized sums within 1e-12; outside this bound is rejected.
- Sigmoid: analytic 0.1, 0.5, 0.9 at midpoint-width/2, midpoint,
  midpoint+width/2; numeric tolerance 1e-12.
- Stochastic battery: seed strings `battery-00000` through `battery-08191`, N=8192,
  K=3, per-prior family alpha=1e-6; epsilon=sqrt(log(2*K/alpha)/(2*N)). Priors:
  degenerate [1,0,0], balanced [1/3,1/3,1/3], skewed [.90,.09,.01]. The union
  budget across the three batteries is <=3e-6 under the stated independent-draw
  model; this is a QA heuristic for keyed pseudorandom output, not a proof of RNG
  independence. Seeds/tolerance fixed before results. No rerolling.
- Fault campaign: real code mutations in an isolated temporary copy, standard
  NUnit/Unity execution only; must report killed/survived/NOT_RUN. Injection tests
  use known throwing stores and controlled transport. Source-pattern matching is
  not fault-detection evidence.
- Native tests: meaningful predicates, bounded timeouts, no arbitrary sleeps.
  Manual checklist is NOT_RUN until a human records actual inspection.
