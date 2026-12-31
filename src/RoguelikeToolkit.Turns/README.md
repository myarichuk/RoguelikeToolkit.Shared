# RoguelikeToolkit.Turns

Decides who acts next when actions take different amounts of time. Zero dependencies, `netstandard2.1` (Unity 2021.2+), and no
reference to any engine.

```csharp
using RoguelikeToolkit.Turns;

var turns = new TurnQueue<string>();
turns.Schedule("player", delay: 0);
turns.Schedule("goblin", delay: 50);

while (turns.TryStartTurn(out var actor))
{
    if (actor == "player" && !playerHasChosen)
    {
        break;                                   // still the player's turn when you come back
    }

    var cost = Act(actor);                       // 100 for a step, 150 for a heavy blow, ...
    turns.Schedule(actor, cost);                 // ends the turn
}
```

Everyone waits for a moment on one clock, and the earliest has the turn. That covers the usual cases:

- **Slow actions** cost more, so the actor waits longer.
- **Fast actors** pay less: `cost * 100 / speed`.
- **Free actions:** do not schedule. It is still the same actor's turn.
- **Stunned or hasted:** schedule again with the new delay. It replaces the old one.
- **Dead:** `Remove`, also in the middle of its own turn.
- **Poison, burning torches, spawns:** schedule those too. Make `TActor` a type of your own that covers them.

## What you can rely on

- **Ties go to whoever was scheduled first.** Together with a whole-number clock, that makes every replay the same.
- **A turn that has started stays in the queue** until you end it. Saving while the game waits for the player loses nothing.
- `Capture` returns everyone in the order they will act, for a save file or a turn-order display. `Restore` checks what it is
  given before it changes anything.

If you never end a turn, `TryStartTurn` keeps returning the same actor. A loop that hangs usually means a missing `Schedule`.

Apache-2.0.
