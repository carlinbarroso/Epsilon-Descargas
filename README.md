# Epsilon para Windows

## Asistente TPS 3.0.16.1

Esta actualización del asistente permite convertir los TPS reconocidos aunque el lote contenga tablas pendientes. Al convertir, el operador recibe una advertencia con los nombres de los archivos que quedarán fuera y debe confirmar la operación. El asistente valida las salidas, copia los TPS compatibles e identifica los pendientes en `InformeTPS.txt`.

- [Descargar AsistenteTPS 3.0.16.1](https://github.com/carlinbarroso/Epsilon-Descargas/releases/download/asistentetps-v3.0.16.1/AsistenteTPS_3.0.16.1.zip)
- [Instrucciones de uso](AsistenteTPS/LEEME.txt)
- [Código fuente, compilación y notas de versión](AsistenteTPS/README.md)

Extraé todo el ZIP en una misma carpeta y ejecutá `AsistenteTPS.exe`. La aplicación Epsilon y el esquema de destino siguen siendo los de la versión 3.0.16. Para verificar el ZIP, su SHA-256 es `0A4931AE6F7DC71039445DB0A2590BF4E691B8950DF1B7D8C9CFDBF79422ED68`.

## Descargas de la versión 3.0.16

| Archivo | Para qué sirve |
| --- | --- |
| [Epsilon 3.0.16](https://github.com/carlinbarroso/Epsilon-Descargas/releases/download/v3.0.16/Epsilon_3.0.16.exe) | Autoextraíble con la aplicación y AsistenteTPS. |
| [AsistenteTPS 3.0.16](https://github.com/carlinbarroso/Epsilon-Descargas/releases/download/v3.0.16/AsistenteTPS_3.0.16.zip) | ZIP independiente con el asistente, el perfil, los motores y las bibliotecas necesarias. |
| [Epsilon Migrador de Clientes 3.0.16, revisión 1](https://github.com/carlinbarroso/EpsilonMigradorClientes-Descargas/releases/download/v3.0.16-rev1/EpsilonMigradorClientes-3.0.16-rev1.zip) | ZIP para actualizar archivos TPS de puestos clientes a Epsilon 3.0.16. |

[Ver la publicación de Epsilon y sus adjuntos](https://github.com/carlinbarroso/Epsilon-Descargas/releases/tag/v3.0.16)

Para actualizar Epsilon, cerralo en todos los puestos, respaldá la instalación y extraé el autoextraíble en una carpeta temporal. Conservá tus datos, configuración y licencias.

Para usar AsistenteTPS por separado, extraé todo el ZIP en una misma carpeta y ejecutá `AsistenteTPS.exe`. El perfil permite detección automática y selección de copias registradas de `Epsilon_63.dct`, `Epsilon_64.dct` y `Epsilon_6B.dct`. El destino es el esquema de `Epsilon_65.dct`. El ZIP incluye instrucciones en `LEEME.txt`.

La facturación con Bit7 requiere la licencia y el registro de sus componentes en cada instalación. Los paquetes públicos excluyen licencias y datos de clientes.

## Huellas SHA-256

| Archivo | SHA-256 |
| --- | --- |
| `Epsilon_3.0.16.exe` | `3701c14e55de1c3242d5c7b1b8974da2ecb00c03f053a35bac2161712dad4b00` |
| `AsistenteTPS_3.0.16.zip` | `295f5fba602a318718bf95cb004ac874b3d77f38698d1dd317e7d7b4cdacb1f3` |
| `EpsilonMigradorClientes-3.0.16-rev1.zip` | `f4648172e744dc9d60034f03f0c0c76b6cb1ee623af5885343ae3421f089feac` |
