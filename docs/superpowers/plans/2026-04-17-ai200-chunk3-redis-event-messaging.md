# AI-200 Chunk 3 — Redis Event Messaging

Overview

Plan covering Redis pub/sub, Streams, and messaging semantics, delivery guarantees, Redis Streams consumer groups, and a C# lab for building event-driven systems.

Goal

- Teach event messaging patterns in Redis, differences between pub/sub and Streams, and practical examples for Azure apps.

Planned deliverables (5-file treatment)

- README.md
- notes.md (Streams internals, consumer groups, acknowledgement semantics)
- cheat-sheet.md (stream commands, consumer group patterns)
- practice-questions.md
- hands-on-lab.md
- code-examples/redis_event_messaging.cs

Checklist

- [x] README.md
- [x] notes.md covering Streams vs pub/sub and delivery semantics
- [x] cheat-sheet.md with stream/consumer-group commands
- [x] practice-questions.md
- [x] hands-on-lab.md with C# consumer/producer examples
- [x] Add code-examples/redis_event_messaging.cs

Notes & gotchas

- Clarify Streams' at-least-once semantics and how to handle processing idempotency

(Full original content preserved in the monolithic source; this file isolates Redis messaging work.)