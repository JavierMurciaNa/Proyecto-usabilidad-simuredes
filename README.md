# Laboratorio virtual de redes

Proyecto educativo desarrollado en Unity para practicar conceptos básicos de redes en un laboratorio 3D interactivo. Incluye una escena con equipos de red, actividades guiadas y herramientas de interacción para configurar y conectar dispositivos.

## Autoría

Autor original: **JUAN DAVID MARTINEZ MONROY**. Este proyecto se basa en el [repositorio original Laboratorio_Virtual_RC](https://github.com/JuanB312-GPU/Laboratorio_Virtual_RC).

## Funciones

- Explorar el laboratorio y mover equipos de red.
- Conectar dispositivos y puertos dentro de la escena.
- Seguir actividades con marcadores y listas de verificación.
- Abrir una terminal Telnet para comunicarse con un servicio externo.
- Ajustar elementos de la interfaz, como colores y fuentes.

La escena incluye dependencias de XR, pero la interacción por seguimiento de manos no está disponible en esta versión. El menú de inicio muestra los controles de escritorio.

## Requisitos

- Unity **6000.6.4f1**.
- Conexión a internet la primera vez que se abra el proyecto, para que Unity descargue los paquetes declarados en `Packages/manifest.json`.
- Para usar Telnet, un servidor Telnet accesible desde el equipo donde se ejecuta la aplicación.

## Abrir y ejecutar

1. Clona o descarga este repositorio.
2. En Unity Hub, selecciona **Add** y elige la carpeta raíz del proyecto.
3. Ábrelo con Unity 6000.6.4f1 y espera a que termine la importación de paquetes y recursos.
4. Abre `Assets/Scenes/LabScene.unity` y pulsa **Play**.
5. En el menú inicial, pulsa **Iniciar**.

## Controles de escritorio

| Tecla o acción | Función |
| --- | --- |
| `W`, `A`, `S`, `D` o flechas | Moverse |
| `Espacio` | Saltar |
| Ratón | Mirar alrededor |
| Clic izquierdo | Sujetar o mover equipos |
| Clic derecho + ratón | Girar el equipo sujetado |
| `E` | Colocar o conectar cuando la mira esté verde |
| `Esc` | Liberar o recuperar el cursor |

## Configuración de Telnet

La aplicación lee `config.json` desde la carpeta persistente de datos de Unity. Si el archivo no existe, usa `127.0.0.1` como dirección IP y los puertos `8080`, `8081` y `8082` para los primeros dispositivos. Para configurar otros valores, crea el archivo con esta estructura:

```json
{
  "ip": "127.0.0.1",
  "puerto1": 8080,
  "puerto2": 8081,
  "puerto3": 8082,
  "puerto4": 8083
}
```

Reemplaza la IP y los puertos por los datos del servidor Telnet. El servidor debe estar ejecutándose y permitir conexiones desde el equipo que corre el laboratorio.

## Estructura principal

- `Assets/Scenes/` — escena principal del laboratorio.
- `Assets/Scripts/` — lógica de interacción, actividades, configuración y conexión Telnet.
- `Assets/` — modelos, materiales, interfaces, audio y demás recursos.
- `Packages/manifest.json` — paquetes y dependencias de Unity.
- `ProjectSettings/` — configuración del proyecto.

## Notas

- Las carpetas generadas por Unity, como `Library/`, no se incluyen en Git; Unity las crea al abrir el proyecto.
- Este repositorio no incluye un servidor Telnet.
