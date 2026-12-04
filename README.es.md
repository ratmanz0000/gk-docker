# GK Docker

[English](README.md) · [Русский](README.ru.md) · [Українська](README.uk.md) · [Deutsch](README.de.md) · [Español](README.es.md)

Panel acoplable para calibrar documentos de una sola página de CorelDRAW en Windows con tres puntos de referencia. Muestra coordenadas GK-42 en metros enteros y, opcionalmente, el código de la celda junto al puntero. Permite copiar los puntos como CSV.

## Instalación

Extrae el paquete en una carpeta local fija. En CorelDRAW, pulsa Alt+F11 y después Ctrl+G. Sustituye la ruta de ejemplo por la ruta real de la DLL y ejecuta cada línea por separado. La primera línea debe mostrar el nombre de la DLL. Si no aparece, corrige la ruta antes de registrar el panel.

```vb
? Dir$("D:\GK-Docker\GK42.Overlay06.dll")
Application.FrameWork.AddDocker "e8e4d370-08e4-4a04-957c-b3f726257058", "GK42.Docker", "D:\GK-Docker\GK42.Overlay06.dll"
Application.FrameWork.ShowDocker "e8e4d370-08e4-4a04-957c-b3f726257058"
```

Abre un CDR de una sola página. Carga una calibración existente o marca tres puntos de referencia y guarda la calibración. La interfaz del panel está en ruso. No se necesitan permisos de administrador.

Si el panel queda vacío tras registrarlo por primera vez con una ruta incorrecta, cierra CorelDRAW por completo, ábrelo de nuevo y registra la ruta correcta con un GUID nuevo en ambos comandos. Esto resolvió el problema en la compilación 24.3.1.526. El usuario también confirmó que funciona en CorelDRAW 2025.
