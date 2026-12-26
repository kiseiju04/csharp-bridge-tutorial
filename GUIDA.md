# Dal primo oggetto alle patch tra mod

Apri PowerShell 7 nella cartella del tutorial. Servono JDK 21 e SDK .NET 10. Esegui `./Setup.ps1`, poi `./Tutorial.ps1 build`. Per avviare un client di sviluppo usa `./Tutorial.ps1 client -Loader forge` o sostituisci `forge` con `neoforge`. Il [README](README.md) descrive anche l'installazione in un profilo normale.

## 1. Segui una registrazione

Apri [mod.json](src/Tutorial/mod.json). Il loader legge l'identificativo, l'assembly e la classe di ingresso. In [Register](src/Tutorial/BridgeTutorialMod.cs) cerca `survey_wand`. Il nome locale diventa `bridge_tutorial:survey_wand`. Il modello e la ricetta usano lo stesso identificativo.

1. In un mondo di prova con i comandi abilitati esegui `/bridge_tutorial kit`. Il comando richiede livello 2. In alternativa metti la polvere di luminite in alto a destra e un bastone in basso a sinistra nella griglia 2×2 per fabbricare la bacchetta.
2. Usa la bacchetta sul terreno con aria sopra. Il callback calcola il blocco superiore, verifica lo spazio e piazza un segnavia luminoso. Solo un piazzamento riuscito aggiorna il contatore e applica 40 tick di ricarica.
3. Controlla `/bridge_tutorial uses`. Interagisci con il segnavia per leggerne le coordinate. Salva e riapri il mondo per verificare la persistenza. Il contatore è comune a tutto il mondo. `/bridge_tutorial reset` cancella la chiave e richiede livello 2.
4. In sopravvivenza, con salute ridotta, usa una benda in aria. Recuperi fino a quattro punti salute. Il test [Dressing](tests/GameTests/Gameplay.cs) ripete subito l'azione per verificare che la seconda benda resti nell'inventario.

**Esercizio** Modifica `game.Heal(4)` in `game.Heal(6)`. Il test parte da 8 punti salute. Aggiorna il valore atteso da 12 a 14 e ripeti il test.

## 2. Passa dal bridge a Java

[NativeFeatures](src/Tutorial/NativeFeatures.cs) distingue il bus di registrazione del loader dagli eventi di gioco. Il nome dell'evento di danno cambia tra Forge e NeoForge. L'esempio annulla il danno per le entità con il tag `tutorial_shield`. In un mondo di prova evoca due maiali, assegna il tag a uno solo e confronta il danno.

```mcfunction
/summon minecraft:pig ~ ~ ~ {Tags:["tutorial_shield"]}
/summon minecraft:pig ~3 ~ ~
```

Per registrare l'oggetto luccicante il codice crea una sottoclasse di Item e inverte la risposta di `isFoil` tramite `CallSuper`. Il proxy Supplier rimane valido per la registrazione. Il callback creato con `BindJava` serve per tutta la vita della mod.

Con `/bridge_tutorial time` leggi i tick del mondo. Con `/bridge_tutorial java` controlla classe, firma, riferimento e comparatore Java. Il risultato atteso è `java.lang.String/3/0/True`. In [JavaLesson](src/Tutorial/JavaLesson.cs) la firma `()I` indica zero argomenti e un intero. `Retain` conserva un riferimento oltre il callback. Abbina un `Release` quando hai finito.

## 3. Porta un risultato asincrono sul server

Esegui `/bridge_tutorial square 12` con livello 2 e poi `/bridge_tutorial square`. Dopo un tick utile leggi 144. [AsyncLesson](src/Tutorial/AsyncLesson.cs) simula una breve attesa con Task.Delay. Una sola operazione per server può essere in corso. Il risultato è condiviso fra operatori. Ogni avvio crea una nuova coda.

Copia solo dati C# nel lavoro asincrono. Usa il contesto del tick successivo per agire sul mondo. Non conservare il GameContext e non usare async void per decidere se annullare un evento.

## 4. Invia un pacchetto da una schermata

Entra nel mondo, chiudi la chat, premi F8 e seleziona **Invia ping**. Se il tasto è già assegnato, modifica i controlli di Minecraft. [ClientPanel](src/Tutorial/ClientPanel.cs) gestisce input, pulsante e disegno. [PingPanelMod](src/Tutorial/PingPanelMod.cs) crea il canale su entrambi i lati e istanzia la schermata solo sul client.

Il server accetta una stringa GUID di 32 caratteri e risponde al mittente identificato dal contesto. Il client confronta la risposta con la richiesta in attesa. Il tempo mostrato include il viaggio completo. Dopo cinque secondi senza risposta viene visualizzato un errore.

## 5. Confronta gli interventi sulla JVM

Leggi [MarkerMixins](src/Tutorial/MarkerMixins.cs) insieme alla sezione mixins del manifest e al test [Injections](tests/GameTests/Tests.cs).

| Intervento | Effetto osservabile sul segnale luccicante |
| --- | --- |
| Inject HEAD e RETURN | Durata 37 e chiave di traduzione con suffisso _mixin |
| Inject INVOKE cancellabile | grow(2) lascia invariata la pila |
| Redirect | limitSize(8) porta da 10 a 7 |
| ModifyArg e ModifyArgs | shrink(2) e consume(3, null) tolgono un elemento ciascuno |
| ModifyVariable e ModifyConstant | setCount(99) scrive 9 e isStackable restituisce false |
| Overwrite e invoker | getBarWidth restituisce 7 per il segnale |
| Local capture e accessor | copyWithCount(13) crea una copia da 12 mantenendo l'originale da 9 |

L'overwrite sostituisce un metodo di ItemStack per tutti gli oggetti. Per gli altri oggetti delega a Item. Può entrare in conflitto con altre mod. Evita di installare contemporaneamente Fieldcraft.

`/bridge_tutorial bootstrap` conferma l'esecuzione anticipata. In [BootstrapBytecode](src/Tutorial/BootstrapBytecode.cs) la prima trasformazione aggiunge un metodo che restituisce 41. La seconda modifica l'operando a 42. Verifica con `/bridge_tutorial bytecode`. Se cambi versione di Minecraft ricontrolla descrittori e punti di iniezione.

## 6. Intervieni su un'altra mod C#

Avvia senza Compat, prova `/bridge_tutorial probe` e annota `8 / 54 / 102`. Riavvia con `-Compat`. Ora il comando restituisce `42 / 17 / 102`.

La prima patch raddoppia 3, cambia la costante IL da 5 a 8, aggiunge 7 e infine raddoppia il risultato. La seconda evita l'originale e restituisce 17. L'overload che riceve una stringa resta invariato. Controlla i tipi esatti in [managedPatches](src/Compat/mod.json).

Per un'integrazione concordata usa prima l'API versionata. `/bridge_tutorial_compat api` passa 5 e riceve 8 grazie all'hook. I due assembly usano record indipendenti con campi equivalenti. Una versione sconosciuta e una dipendenza opzionale assente fanno restituire false a TryCall.

## 7. Ripeti le verifiche

Dopo aver letto e accettato l'[EULA di Minecraft](https://www.minecraft.net/eula), esegui i due comandi test del [README](README.md). I GameTest sono sincroni. La verifica async legge un calcolo iniziato all'avvio del server. Per gli esiti e i limiti consulta [TESTS.md](TESTS.md).

Altri strumenti del kit, dalla radice del progetto

```powershell
./.tools/csbridge-pack templates
./.tools/csbridge-pack inspect artifacts/BridgeTutorial.jar
./Tutorial.ps1 bindings -Loader forge
./Tutorial.ps1 bindings -Loader neoforge
```

I binding generati per net.minecraft.resources finiscono in artifacts. Confronta i file prima di includerne uno nel progetto. Se il ripristino Gradle fallisce per certificati o cache incompleta, verifica il JDK, l'accesso ai repository e il certificato della rete. Per compilare i JAR è sufficiente il kit verificato con i pacchetti locali.
