# Examples and seed ledger

`synthetic-v1/` is a complete, **synthetically authored schema illustration**.
It was generated from documented fixture defaults and the separately committed
seed ledger. It is not output from C#, Unity, a player, a participant, a simulated
physics run or an executed exposure measurement. Even its acknowledgement is an
illustrative `simulated=true` dummy receipt, not an observed transport result.

The folder includes strict full launch JSON and World/Day/Drive/Probe,
Checkpoint/Participant/ProfileJournal, response, payload/outbox and seed records.
The `authored-store/` view wraps the same examples in the on-disk envelope format
so reviewers can inspect parent hashes and transaction structure. It is not a
second runtime authority. Do not put these files into a production data root.

`EXAMPLE_PROVENANCE.json` identifies the authoring tool/scope. The independent
Python check validates envelopes, references and illustrated completion rules.
A written C# test also parses/validates the examples; that test is **NOT_RUN**.
The native player smoke script requires a real player process, native completion
sentinel, `smoke.json` and output inspection; these illustrations cannot substitute.

`golden/` at repository root is different: its seed/assay expectations were
committed before implementation. Test scripts cannot update them. The full
recorded stochastic seed battery is under `verification/logs/independent-oracles-01/`.
`tools/author_examples.py` refuses existing destinations; example authoring is not
a golden-refresh or test-repair operation.
