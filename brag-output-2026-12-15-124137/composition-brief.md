# Hyperframes Composition Brief: TiendaCaja

## Objective
Create a short launch-style brag video for TiendaCaja.

## Output
- Composition directory: `brag-output/composition/`
- Rendered video: `brag-output/brag.mp4`
- Format: landscape — 1920x1080
- Duration: ~22 seconds (flex to voiceover; max 25)

## Source Material
- Project root: `E:\Repos\StockControl`
- Primary files read: `src/StockControl.Web/src/app/paginas/landing.component.ts`, `prototipo-web/css/estilos.css`, `src/.../sobre-nosotros.component.ts`, `Manual-de-usuario.md`, `backlog/History.md`
- Product name: TiendaCaja
- Tagline / strongest claim: Controlá tu negocio desde un solo lugar.
- Key UI or visual moment to recreate: reel de la landing — carrito con total $ 5.900 y botón Cobrar; muestra tienda Almacén del barrio
- Copy that must appear verbatim:
  - TiendaCaja
  - Controlá tu negocio desde un solo lugar.
  - 7 días gratis
  - Sin instalar nada
  - Desde PC o celular
  - Cobrar
  - Punto de venta, stock y tienda online
  - Probalo 7 días gratis.
  - (UI): Coca 500, Pan lacteal, Agua 2 L, $ 5.900, Almacén del barrio, Gaseosa 500, Agregar

## Creative Direction
- Tone preset: polished
- Creative direction: film corto de producto local; todo el texto en español rioplatense
- Interpretation: 4 escenas, holds largos, tipografía liviana, crossfades 0.6–0.8s; sin humor forzado
- Angle: mostrador real + tienda online en un solo producto, presentado con calma
- Hook: marca TiendaCaja a escala + claim de la landing
- Outro / punchline: TiendaCaja · Probalo 7 días gratis
- Avoid:
  - Generic SaaS language
  - Abstract filler visuals
  - Unrelated visual redesign
  - English on screen
  - Real customer data (solo ejemplos de la landing)

## Visual Identity
- Background: `#f4efe4`
- Text: `#1b241f`
- Accent: `#1d4a38` / `#2a6b52`; charge `#c45c1a`
- Display font: "Segoe UI", "IBM Plex Sans", system-ui, sans-serif
- Body font: same
- Visual references from the project: panel `#fffdf8`, line `#d9d0c0`, forest sidebar feel, reel-marco shadow, botón Cobrar naranja

## Storyboard
Use `brag-output/brag-plan.md` as the creative contract.

Scene summary:
1. Marca y promesa — ~4.5s — TiendaCaja + Controlá tu negocio…
2. Cobrar en caja — ~7s — carrito UI + Cobrar
3. Promesas + tienda — ~7s — tres promesas + Almacén del barrio
4. Cierre — ~3.5s — logo + CTA

## Audio
- Audio role: warm corporate bed
- Audio arc: cama bajo VO → clicks de UI → payoff de logo → fade
- Music: happy-beats-business-moves-vol-11-by-ende-dot-app.mp3
- Music treatment: duck 0.12–0.15 under voiceover; slight rise on outro; 1s fade-out
- Music cue guidance: bundled preset `C:\Users\lauta\.agents\skills\brag\assets\music\cues\happy-beats-business-moves-vol-11-by-ende-dot-app.music-cues.md` (~114.8 BPM); strong cues 1.60, 5.80, 12.65, 17.91, 22.65
- Audio-reactive treatment: subtle; forest glow / card presence from RMS
- Audio-coupled moments:
  - Scene 2 — sequential cart lines + Cobrar click
  - Scene 3 — three promise labels + Agregar
  - Scene 4 — final logo
- SFX selection guidance: low HF risk; impactSoft_medium_*, interface/click_*, interface/bong_001
- SFX analysis guidance: `C:\Users\lauta\.agents\skills\brag\assets\sfx\sfx-analysis.md`
- Exact SFX choice: Hyperframes decides after animation exists
- Audio files: copy music + selected SFX into composition/assets/
- Voiceover: enabled — Kokoro `ef_dora` (Spanish), script in brag-plan.md → `assets/voiceover.wav` on its own track; duck music under VO

## Hyperframes Instructions
Load hyperframes / hyperframes-cli / hyperframes-registry / media-use. Skip storyline/SPEC/REVIEW. Gate: `npx hyperframes check`.

Requirements:
- Show real UI recreation from landing carrito + tienda muestra
- All on-screen text in español rioplatense
- Readable holds; 15–25s total
- Music + sparse SFX + voiceover
- Beat-lock 1–3 major moments; beat-grid for sequential promises/lines when readable
- Local render only
