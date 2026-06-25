# Celeste Multiplayer

Mod local de multijugador para [Celeste](https://www.celestegame.com/) con [Everest](https://everestapi.github.io/).

## Caracteristicas

- Hasta 6 jugadores en la misma pantalla (split-screen)
- Controles configurables por jugador (teclado y hasta 4 mandos)
- Colores de dash y cabello personalizables por jugador
- Transiciones de sala compatibles con cualquier jugador
- Dialogos: cualquier jugador puede hablar; solo uno a la vez
- Modos de muerte configurables

## Requisitos

- Celeste 1.4.0+ con Everest instalado
- .NET 8 SDK (solo para compilar)

## Instalacion (jugadores)

1. Descarga la ultima release o compila el mod.
2. Copia la carpeta `CelesteMultiplayer` dentro de `Celeste/Mods/`.
3. Debe contener `everest.yaml`, `CelesteMultiplayer.dll` y los metadatos del mod.

## Compilar

```bash
cd Mods/CelesteMultiplayer
dotnet build
```

La DLL se copia automaticamente a la carpeta del mod.

## Configuracion

En el juego: **Mod Options → Celeste Multiplayer**

- **Numero de jugadores**: 1–6
- **Controles**: asignacion de mando/teclas por jugador
- **Colores de dash / cabello**: abre **Ajustar colores** dentro de cada submenu

## Licencia

MIT — libre para usar, modificar y compartir con la comunidad.
