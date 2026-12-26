# C# Bridge Tutorial

Build a Minecraft mod in C# and run the same mod JAR on **Minecraft 1.21.1** with **Forge 52.1.0** or **NeoForge 21.1.219**. Uses the public [C# Bridge 0.2.8 development kit](https://github.com/kiseiju04/csharp-bridge/releases/tag/v0.2.8).

**[Guida pratica in italiano](GUIDA.md)** · [Test results](TESTS.md) · [Bridge documentation](https://github.com/kiseiju04/csharp-bridge)

## Start here

Install PowerShell 7, JDK 21 and the .NET 10 SDK for your architecture. Set JAVA_HOME to your JDK. Check that `dotnet --version` starts with 10 in this directory.

```powershell
./Setup.ps1
./Tutorial.ps1 doctor
./Tutorial.ps1 build
./Tutorial.ps1 client -Loader forge
```

Setup verifies the pinned SHA-256 before extraction. To use an existing kit, pass `-KitArchive ./csharp-bridge-devkit-0.2.8.zip` to Setup. Gradle needs access to its repositories for the first development launch. Use `-Offline` only with a complete cache.

For an installed game, put the matching **one** bridge JAR from `.kit/bridge` and `artifacts/BridgeTutorial.jar` in the mods directory on both sides. Optionally add `artifacts/Compat.jar` on both sides. Leave GameTests.jar out of normal play. An installed game needs Java 21 and the .NET 10 runtime.

Use a fresh creative world with commands enabled. Run `/bridge_tutorial kit`, use the wand on a block with air above it and run `/bridge_tutorial uses`. Press **F8** and click **Send ping**. Try `/bridge_tutorial probe` with and without the companion after restarting.

This teaching project includes a global ItemStack overwrite. Use a disposable profile away from other mixin demonstrations, especially Fieldcraft. Only install trusted managed mods. They can run native and .NET code with your account's permissions.

![Tutorial panel after a successful local ping](reports/neoforge.png)

## Read the code in order

| Lesson | Entry point | Experiment |
| --- | --- | --- |
| Items, blocks, commands, join, health and saved data | [BridgeTutorialMod](src/Tutorial/BridgeTutorialMod.cs) | Change the dressing's heal amount and update its test |
| Recipe, loot, item models and English/Italian labels | [resources](src/Tutorial/resources) | Change the wand recipe |
| Server events, mod bus, dynamic subclasses, proxies | [NativeFeatures](src/Tutorial/NativeFeatures.cs) | Compare a pig tagged `tutorial_shield` with a normal pig |
| JVM reflection and handle lifetime | [JavaLesson](src/Tutorial/JavaLesson.cs) | Run `/bridge_tutorial java` |
| Async processing | [AsyncLesson](src/Tutorial/AsyncLesson.cs) | Run `/bridge_tutorial square 12` and then `/bridge_tutorial square` |
| Networking, input, rendering and screens | [Channel](src/Tutorial/PingPanelMod.cs) · [Panel](src/Tutorial/ClientPanel.cs) | Check round-trip time on a dedicated server |
| Mixin injection, local capture, accessors and invokers | [Declarations](src/Tutorial/mod.json) · [Callbacks](src/Tutorial/MarkerMixins.cs) | Trace each modification in the injections test |
| Early loading and JVM bytecode | [Bootstrap](src/Tutorial/BootstrapMixins.cs) · [ASM](src/Tutorial/BootstrapBytecode.cs) | Compare the initial constant 41 with the reported 42 |
| Versioned APIs, hooks and managed IL patches | [Provider](src/Tutorial/TargetMod.cs) · [Consumer](src/Compat/CompatMod.cs) · [Patch targets](src/Compat/mod.json) | Follow the patched integer overload |
| Server integration tests | [GameTests](tests/GameTests) | Compare reports for both profiles |

## Development commands

After reading and accepting the [Minecraft EULA](https://www.minecraft.net/eula), use `-AcceptEula` for the first server launch of each profile.

```powershell
./Tutorial.ps1 check
./Tutorial.ps1 test -AcceptEula
./Tutorial.ps1 test -Compat -AcceptEula
./Tutorial.ps1 server -Loader neoforge -Compat -AcceptEula
# In another terminal
./Tutorial.ps1 client -Loader neoforge -Compat
```

Tests default to both loaders. Use `-Loader forge` or `-Loader neoforge` to narrow the run. Look in `artifacts/reports/base` and `artifacts/reports/companion` for JUnit and logs. See [the test notes](TESTS.md) for what was verified and how.

Adapted from the MIT-licensed Fieldcraft, Ping Panel and interoperability examples by Gabry. [MIT license](LICENSE).

