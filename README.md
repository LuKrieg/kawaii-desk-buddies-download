<div align="center">

# Kawaii Desk Buddies

Un personajito que vive en tu escritorio y teclea contigo. ✨

<img src="media/momonga.gif" width="300" alt="Momonga tecleando"> <img src="media/maomao.gif" width="300" alt="Maomao tecleando">

## [⬇️ Descargar para Windows](https://github.com/franc1sc0sv/kawaii-desk-buddies-download/releases/latest/download/KawaiiDeskBuddies.exe)

Windows 10 / 11 · 10 MB · no se instala nada

</div>

## Cómo usarlo

1. Descarga `KawaiiDeskBuddies.exe` con el botón de arriba.
2. Ábrelo con doble clic. ¡Listo!

Si Windows muestra **"Windows protegió tu PC"**, haz clic en **Más información → Ejecutar de todas formas**.
Sale porque la app no tiene firma digital de pago, no porque haga algo raro.

## Qué hace

- Teclea cuando tú tecleas: la patita va justo a la tecla que presionas.
- Usa el mouse cuando tú lo usas.
- Respira, se emociona, suda si borras mucho y se duerme si te vas. 💤
- Tres personajes: **Momonga**, **Cinnamoroll** y **Maomao**.
- Gorros, teclados, mouse y mesitas en el color que quieras.

<div align="center">
<img src="media/settings-buddy.png" width="420" alt="Ajustes: personaje"> <img src="media/settings-hats.png" width="420" alt="Ajustes: gorros">
</div>

## Controles

| | |
|---|---|
| Moverlo | Arrástralo |
| Ajustes | Doble clic sobre él |
| Más opciones | Ícono junto al reloj (cambiar personaje, iniciar con Windows, salir…) |

Gasta casi nada: unos 20 MB de RAM y menos de 1 % de CPU.

## Desinstalar

Ciérralo desde el ícono junto al reloj y borra el `.exe`.
Sus ajustes viven en `%APPDATA%\kawaii-desk-buddies` por si también quieres borrarlos.

---

## ✨ Cajita Kawaii Companion (Complemento en este fork)

Este fork añade **`KawaiiDeskBuddiesCompanion.exe`** (código fuente en [`companion/`](companion/)), un complemento/overlay ligero en Windows (WPF / .NET Framework nativo, ~62 KB, sin instalaciones extra) que se acopla automáticamente junto a `KawaiiDeskBuddies.exe`:

- **🎀 Cajita interactiva al lado derecho del personaje** (al otro lado del mouse): sigue a tu buddy automáticamente por la pantalla. Puedes arrastrarla para ajustar su posición exacta o cambiarla de lado desde el menú.
- **🎨 Acceso rápido para personalizar**: abre el menú de ajustes de `KawaiiDeskBuddies.exe` directamente desde la cajita.
- **🍓 Dar de comer**: elige entre **Fresa**, **Pastelito**, **Dango**, **Galletita** o **Cupcake**; el premio vuela hacia tu personaje con animación de mordidas, miguitas, brillo feliz, globito kawaii `(≧◡≦) ♡` y lluvia de corazones flotantes.
- **🫧 Burbujero mágico en pantalla completa**: entrega un burbujero pastel a tu personaje y llena toda la pantalla de burbujas iridiscentes de varios colores pastel con formas de **círculos, estrellas y corazones** (sin bloquear tus clics ni tu trabajo).

### Cómo usar el complemento

1. Abre `KawaiiDeskBuddies.exe` como siempre.
2. Abre **`KawaiiDeskBuddiesCompanion.exe`** con doble clic.
3. Haz clic en la **cajita** junto a tu personaje (o usa su ícono en la bandeja del sistema junto al reloj).

### Compilar desde el código fuente

No necesitas instalar SDKs adicionales; usa el compilador integrado de Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\companion\build.ps1
```

---

<sub>Fan art hecho por gusto, sin fines de lucro. Momonga pertenece a Nagano / Chiikawa, Cinnamoroll a Sanrio y Maomao a The Apothecary Diaries (Natsu Hyūganatsu). No es un producto oficial.</sub>
