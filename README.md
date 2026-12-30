# Profili PC

App per Windows 10 e 11 che si adatta al portatile di chi la usa: a ogni avvio riconosce processore, grafica, schermo e batteria, e calcola i profili per quel PC. Non c'è niente da configurare. Funziona anche sui PC fissi.

> **Stato: in sviluppo.** Il codice compila e l'interfaccia è stata controllata con dati di esempio, ma questa versione non è ancora stata provata su Windows.

## Profili

| Pulsante | Cosa fa |
| --- | --- |
| Automatico (solo portatili) | Massimo con il caricatore, risparmio a batteria |
| Massime prestazioni | Turbo pieno, core attivi, schermo alla frequenza più alta |
| Risparmio | Limita il processore, spegne il turbo, schermo a 60 Hz |
| Torna come prima | Riattiva il piano energetico precedente ed elimina ciò che l'app ha aggiunto |

## Come si adatta

Nessun valore è legato a un modello preciso. L'app legge dal PC:

- Processore: numero e tipo di core, modelli a basso consumo, Ryzen X3D a due chiplet
- Grafica: opzioni energetiche dei driver Intel e AMD, se presenti
- Schermo: frequenze disponibili alla risoluzione in uso
- Batteria: presente o assente

Applica solo le impostazioni che quel PC supporta. In risparmio non alza i limiti che l'utente tiene già più bassi e non tocca la luminosità.

Le regole sono in `src/Core.cs`, classe `Regole`.

## Cosa modifica in Windows

L'app lavora su una copia del piano energetico attivo e non tocca l'originale. Salva il piano di partenza in `C:\ProgramData\ProfiliPortatile`. Nelle versioni recenti di Windows 11 cambia anche la modalità di risparmio energia, dopo averla salvata.

Prima di cancellare l'app, premi **Torna come prima**.

## Privacy

L'app non si collega a internet e non invia dati. Le informazioni sull'hardware restano nella finestra. Solo la versione di prova le scrive in `esito-prova.txt`: controllalo prima di condividerlo.

## Compilare

Apri `compila.cmd`. Usa il compilatore di .NET Framework 4, già incluso in Windows, e crea in `bin`:

- `Profili PC.exe`: l'app
- `Prova Profili PC.exe`: preme tutti i pulsanti da sola, rimette il piano di partenza e scrive `esito-prova.txt` accanto a sé

L'app chiede i permessi di amministratore e non ha firma digitale, quindi Windows può mostrare un avviso.

## Limiti

- Ventole e potenza delle schede NVIDIA si regolano solo dai programmi del produttore.
- In Automatico la frequenza dello schermo cambia solo con l'app aperta.
