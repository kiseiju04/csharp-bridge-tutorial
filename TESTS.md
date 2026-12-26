# Test results for 1.0.0

Minecraft 1.21.1 on Windows x64, Temurin 21.0.5, .NET SDK 10.0.403 and the public C# Bridge 0.2.8 kit.

| Loader | Main mod alone | Main mod with Compat |
| --- | --- | --- |
| Forge 52.1.0 | [8 passed](reports/forge-base.xml) | [8 passed](reports/forge-companion.xml) |
| NeoForge 21.1.219 | [8 passed](reports/neoforge-base.xml) | [8 passed](reports/neoforge-companion.xml) |

Each run used the same eight cases. The suite itself is present in all four test runs. Loader logs confirmed which assemblies were loaded. All four sets of staged mod files matched the built JARs by SHA-256.

| Case | Assertion |
| --- | --- |
| java_handles | Class, member lookup, JVM string reference handling, comparator and retained string |
| startup | Early injection ran, the transformed method returns 42 and the server tick collected 49 |
| interop | API version mismatch, hook, patch order, skipped original and unchanged overload |
| marker_block | Place and look up a registered block in the native fixture |
| injections | Foil subclass, injection families, cancellation, local capture, accessor, invoker and vanilla stick control |
| wand | Recipe lookup, mock player, placement, cooldown and counter via the command dispatcher |
| dressing | One heal and one consumption across two immediate uses |
| shield | Damage on tagged and untagged pigs |

## Execution environment

Setup used a local copy of the release archive, verified by hash. The build used the packaged CLI and local NuGet feed. The Gradle classpath check and standard CLI test launch were blocked by incomplete caches and TLS certificate errors. For these reports a local JVM test adapter enabled the loaders' GameTest mode in separate copies of the installed servers. It changed the production-mode check in the two loaders' GameTest hooks in memory. It did not modify the mod JARs, assertions or reports. It is not part of this repository. For normal development use the kit's Gradle runner as described in the README.

The client checks use normal installed loader profiles and dedicated servers on loopback with an offline test identity, without the adapter or GameTests.jar. They exercise F8 and a text-channel round trip with Compat installed. Local latency is a single observation. It is not a benchmark.

The panel displayed [42 ms on Forge](reports/forge.png) and [32 ms on NeoForge](reports/neoforge.png).

## Scope

The examples cover SDK feature families. They do not enumerate every method, event or Minecraft class. Tests do not establish compatibility with arbitrary modpacks, other versions, public authentication, world migration or long-running workloads. Recheck save persistence after restart, localization, permissions and the network timeout manually before adapting the project for production.

