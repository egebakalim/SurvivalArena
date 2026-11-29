# Survival Arena — Project Instructions

## Project Overview

Survival Arena is a portrait-oriented 2D survival roguelite inspired by Vampire Survivors.

This is a four-day game development portfolio project intended to demonstrate Unity development, software engineering principles and AI-assisted development.

The developer has a software engineering background and is learning professional game development.

## Technology Stack

- Unity 6.3 LTS
- C#
- Universal Render Pipeline (Universal 2D)
- Unity Input System
- Rigidbody2D physics
- TextMeshPro
- Primary platform: iOS
- Secondary platform: WebGL
- Git version control

## Project Scope

- One playable character
- One arena environment
- Three enemy types
- Three weapons
- Automatic combat and targeting
- Experience pickups
- Level-up upgrade selection
- Progressive enemy waves
- Five-minute survival sessions
- Game-over and victory screens
- Restart functionality
- Native iOS deployment

Do not expand the project scope without approval.

## Development Roadmap

### Day 1 — Core Gameplay (Completed)

- Player movement and input
- Mobile virtual joystick
- Responsive safe-area UI
- Smooth camera following
- Bounded Tilemap arena
- ScriptableObject enemy definitions
- Enemy pursuit AI
- Off-screen enemy spawning

### Day 2 — Combat and Pooling (Current)

- Milestone 6: Player and enemy health and damage systems
- Milestone 7: Automatic targeting and projectile weapons
- Milestone 8: Enemy and projectile object pooling
- Milestone 9: Game states, survival timer and death screen

### Day 3 — Progression

- Experience pickups
- Level-up system
- Weapon and stat upgrades
- Additional enemy types
- Progressive enemy waves

### Day 4 — Polish and Deployment

- Character and environment artwork
- Animations and visual effects
- Sound effects and music
- UI polish
- Performance profiling
- Native iOS deployment
- Web build
- GitHub publication and documentation

## Architecture Requirements

- Prefer modular MonoBehaviour components.
- Follow separation of concerns and single responsibility principles.
- Prefer composition over deep inheritance.
- Use ScriptableObjects for shared configuration data.
- Never store individual mutable runtime state in shared ScriptableObjects.
- Use C# events for event-driven communication.
- Use interfaces where they provide meaningful decoupling.
- Prefer explicit dependency initialization.
- Avoid unnecessary global managers and singletons.
- Use object pooling for frequently spawned entities when the relevant milestone is reached.
- Separate gameplay logic from presentation.
- Preserve existing working systems.
- Avoid unnecessary architectural complexity.

## Code Standards

- Use descriptive class and variable names.
- Prefer private serialized fields and read-only public properties.
- Keep methods focused on one responsibility.
- Cache frequently accessed component references.
- Avoid Find calls inside Update and FixedUpdate.
- Avoid unnecessary allocations in frequently executed gameplay code.
- Use FixedUpdate for physics-based movement.
- Use LateUpdate for camera following.
- Use appropriate scaled or unscaled time depending on gameplay requirements.
- Validate important references and configuration values.
- Handle initialization, disabling, destruction and pooling safely.
- Subscribe and unsubscribe from events appropriately.
- Add comments explaining non-obvious technical decisions.

## Unity Editor Automation

Where practical, create or extend Editor setup utilities to automate:

- GameObject creation
- Component configuration
- Prefab creation
- ScriptableObject creation
- UI hierarchy configuration
- Inspector reference assignments

Editor utilities must be idempotent and avoid creating duplicate objects or assets.

Use Unity Editor APIs instead of manually generating fragile scene YAML.

Preserve existing user configuration and support Undo where practical.

Provide the exact Unity menu command required to execute each setup utility.

## Project Safety

- Preserve existing Unity .meta files.
- Never modify generated Library or Temp files.
- Do not modify unrelated assets or project settings.
- Do not revert pre-existing user changes.
- Do not install additional packages without approval.
- Do not access unrelated directories.
- Do not launch a second Unity instance against an already-open project.
- Do not automatically commit or push changes.
- Do not delete files or perform destructive Git operations without approval.
- Keep production builds free of development-only debug controls.

## Development Workflow

For every milestone:

1. Inspect relevant existing project files.
2. Understand the current implementation before making changes.
3. Briefly explain the proposed approach.
4. Implement only the requested milestone.
5. Preserve previously working functionality.
6. Review all created and modified code.
7. Run relevant tests where possible.
8. Report all created and modified files.
9. Provide exact Unity Editor integration instructions.
10. Provide a manual gameplay verification checklist.
11. Explain important architectural decisions and trade-offs.
12. Stop before implementing the next milestone.

Do not claim Unity compilation, gameplay testing or performance validation succeeded unless actually verified.

Clearly distinguish completed tests from proposed manual tests.

## Learning Requirements

The developer is preparing for junior game developer interviews.

Explain important Unity concepts, C# techniques, design patterns, performance considerations and architectural trade-offs.

The objective is to understand and maintain the implementation, not simply generate a working game.

Prefer practical, production-oriented solutions appropriate for the four-day deadline.
