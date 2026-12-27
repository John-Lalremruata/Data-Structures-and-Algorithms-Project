# LLM Contribution Reflection — Microsoft Copilot in DSA Optimization

Microsoft Copilot played a structured, high-leverage role across all four activities of the Data Structures and Algorithms project:

1. **Activity 1 — Foundational Code Generation (AVL Binary Tree):**
   - Copilot generated the initial BST structure and then helped implement the four AVL rotation cases (LL, RR, LR, RL) along with height recalculation.
   - Reviewing Copilot's rotation pointers (`RotateLeft` / `RotateRight`) ensured parent-child height updates happened in the exact order required (child first, then rotated root).

2. **Activity 2 — Real-World Algorithm Application (Task Scheduling):**
   - Copilot identified that calling `List.Sort()` after every task insertion degraded scheduling to $O(n^2 \log n)$ for $n$ insertions.
   - It recommended .NET's heap-backed `PriorityQueue<TElement, TPriority>` with a tuple priority key `(Priority, DueUtc, Sequence)` to guarantee $O(\log n)$ operations and deterministic FIFO tie-breaking.

3. **Activity 3 — Performance Analysis & Refinement (Sorting):**
   - Copilot analyzed the $O(n^2)$ Bubble Sort bottleneck and generated a stable Merge Sort ($O(n \log n)$).
   - Upon prompting for memory optimization, Copilot refined the implementation to allocate a single reusable buffer array upfront and add an early-exit check when adjacent halves are already sorted.

4. **Activity 4 — Debugging & Hardening Task Execution:**
   - Copilot helped surface production edge cases in the task runner: null delegates, infinite hangs without timeouts, and unhandled exceptions terminating subsequent queued tasks.
   - It assisted in structuring `ResilientTaskExecutor` with linked `CancellationTokenSource` timeouts, bounded retry backoff, and structured `ILogger` telemetry.

**Overall Reflection:** Microsoft Copilot accelerated algorithm prototyping, complexity analysis, and defensive refactoring, while manual verification of invariants (AVL balance factors, tie-breaking order, buffer bounds, and cancellation propagation) ensured correctness and reliability.
