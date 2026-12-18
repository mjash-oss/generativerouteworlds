# Generative Route Worlds

Generative Route Worlds is a Unity research-game project developed for the POPMEM Lab. It explores how people learn regularities across repeated experiences and remember events from a particular occasion.

The player drives a client along a familiar route. Across drives, the route remains stable while vehicles, activity, events, and aspects of the surrounding context can change. After driving, the player receives a report and completes four text-based memory prompts.

> **Project status:** Active development. 

The project supports the lab’s interest in the distinction between:

- **Knowledge of regularities:** for example, learning that trucks are common near an industrial area.
- **Memory for a particular experience:** for example, remembering an obstruction encountered on one drive.

## The project in brief

1. **Golden World:** a manually authored road environment with a vehicle, route, guidance, zones, traffic controls, and events.
2. **Experiment core:** the systems that configure a session, plan drive contents, record what occurred, collect responses, and support saving and recovery.

## Intended player journey

```text
Choose a profile
    → Complete Driving School
    → Take a guided first commute
    → Repeat the commute with newly sampled content
    → Review the driving report
    → Answer four memory prompts
    → Save and queue records
```

Driving School is currently a **separate Unity scene**. It is intended to use the same underlying driving, detection, and reporting concepts as Golden World.

The four memory prompts ask the player to:

1. Summarize the route.
2. Describe the zones they remember.
3. Describe key moments they remember from their drives.
4. Provide turn-by-turn directions for a relief driver.

## Current implementation

The project is being developed in small, testable pieces. The following describes the current prototype rather than the completed game. 
