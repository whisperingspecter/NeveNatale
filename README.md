# ❄ Neve di Natale

Neve sul desktop di Windows: si posa sopra le finestre e cade quando le scrolli o le sposti.

![Neve sulle finestre, Babbo Natale con lo striscione, pupazzo e giradischi](docs/anteprima.png)

*Scena dimostrativa disegnata dal programma.*

## Cosa fa
- **Neve sulle finestre**: si accumula solo dove il bordo superiore è visibile e segue gli angoli arrotondati di Windows 11.
- **Scroll**: con la rotellina la neve della finestra cade a grumi e si posa più in basso.
- **Terra**: cumulo sopra la barra delle applicazioni, con un pupazzo di neve quando è alto.
- **Luci** sulla finestra attiva, che lampeggiano a tempo di musica.
- **Radio di Natale**: un giradischi che mostra e comanda il brano in riproduzione (Spotify o qualsiasi lettore visibile nei controlli multimediali di Windows).
- **Babbo Natale** con slitta, renne, striscione personalizzabile e regali.
- **Mouse**: il movimento sposta i fiocchi e spazza via i cumuli.
- Si nasconde da sola con film e giochi a schermo intero.

## Compilare e avviare
Servono Windows 10 (2004) o 11 e il [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet run --project src/NeveNatale -c Release
```

Compare l'icona ❄ vicino all'orologio: clic destro per il menu, doppio clic per la pausa.

Test automatici (neve, fiocchi, disegno, radio, impostazioni, conto alla rovescia):

```powershell
dotnet test
```

## Com'è fatto
- `Surface.cs`: la neve accumulata su una finestra o a terra
- `Model.cs`: i fiocchi e come si muovono
- `SnowApp*.cs`: il programma, diviso per argomento (ciclo, finestre, caduta, Babbo Natale, menu, musica)
- `SnowPainter.cs`, `LightsPainter.cs`, `SantaPainter.cs`, `PlayerPainter.cs`: i disegni, separati dallo stato del programma
- `PlayerForm.cs`, `Media.cs`, `AudioMeter.cs`: finestra del giradischi, controlli multimediali e livello audio
- `Art.cs`, `Canvas.cs`, `Overlay.cs`: immagini pronte e finestra trasparente
- `Native.cs` e `MouseHook.cs`: chiamate a Windows

## Scorciatoie
- `Ctrl+Alt+N` pausa
- `Ctrl+Alt+B` fa passare Babbo Natale
- opzione `/babbo` all'avvio: Babbo Natale dopo 3 secondi

## Impostazioni
Si cambiano dal menu e si salvano in `%APPDATA%\NeveNatale\impostazioni.ini`. Nello stesso file, `striscione=` è il testo dello striscione e `playlist=` il link aperto da ▶ quando non suona niente (nell'app di Spotify se è installata, altrimenti nel browser). Gli errori finiscono in `errori.log`, nella stessa cartella.

## Limiti noti
- Lo scroll da tastiera non fa cadere la neve.
- Le finestre dei programmi avviati come amministratore non ricevono l'effetto scroll.

## Licenza
[MIT](LICENSE)
