# AudioSwitcher

Aplicación ligera y nativa para la barra de tareas de Windows 10/11 que permite **cambiar la salida de audio con un solo clic** y **controlar el volumen con la rueda del ratón**.

## Características
- **1 clic izquierdo** en el icono de la barra de tareas: cambia inmediatamente al siguiente dispositivo de salida de audio (consola, multimedia y comunicaciones).
- **Rueda del ratón encima del icono**: sube o baja el volumen del dispositivo activo de 2% en 2% (desilencia automáticamente si subes el volumen).
- **Clic central (rueda)** encima del icono: silencia o reactiva el audio (*Mute*).
- **Clic derecho**:
  - Seleccionar cualquier dispositivo de salida manualmente.
  - Elegir qué dispositivos entran en el ciclo de 1 clic (*Dispositivos en el ciclo (1 clic)*), ideal para ignorar salidas HDMI o virtuales que no uses.
  - Activar o desactivar el aviso flotante.
  - Activar o desactivar **Iniciar con Windows**.
- **Icono dinámico**: cambia automáticamente entre **altavoces** (verde) y **auriculares** (azul) y se adapta al tema claro u oscuro de tu barra de tareas.
- **Aviso flotante (OSD)** minimalista junto al reloj al cambiar de dispositivo o ajustar el volumen, sin robar el foco.
- **Sin dependencias externas**: programada en C# (.NET 8) usando directamente las APIs nativas de Windows (`Core Audio` + `Raw Input`).

## Descarga e instalación
1. Ve a la sección [**Releases**](../../releases/latest) y descarga `AudioSwitcher-v1.0.0.zip`.
2. Descomprime la carpeta donde prefieras (por ejemplo `Documentos\AudioSwitcher`).
3. Ejecuta `AudioSwitcher.exe` *(requiere [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) en Windows)*.
4. **Consejo para Windows 11:** abre la flechita (`^`) de la barra de tareas junto al reloj y **arrastra el icono de AudioSwitcher** hacia la barra de tareas para tenerlo siempre visible a 1 clic.

## Compilar desde el código fuente
Requiere [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0):

```powershell
git clone https://github.com/bverger/AudioSwitcher.git
cd AudioSwitcher
dotnet publish -c Release -p:DebugType=None -p:DebugSymbols=false -o publish
```

También puedes comprobar tus dispositivos detectados y el volumen actual desde la terminal:
```powershell
.\publish\AudioSwitcher.exe --list
```

## Licencia
[MIT](LICENSE)
