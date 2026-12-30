# Epsilon para Windows

## Descargas

| Producto | Instalador o ZIP | Publicación en GitHub |
| --- | --- | --- |
| Epsilon 3.0.16 | [Descargar instalador](https://github.com/carlinbarroso/Epsilon-Descargas/releases/download/v3.0.16/Epsilon_3.0.16.exe) | [Epsilon 3.0.16](https://github.com/carlinbarroso/Epsilon-Descargas/releases/tag/v3.0.16) |
| AsistenteTPS 3.0.16.1 | [Descargar ZIP con la guía actualizada](https://github.com/carlinbarroso/Epsilon-Descargas/releases/download/asistentetps-v3.0.16.1/AsistenteTPS_3.0.16.1-doc1.zip) | [AsistenteTPS 3.0.16.1](https://github.com/carlinbarroso/Epsilon-Descargas/releases/tag/asistentetps-v3.0.16.1) |
| Epsilon Migrador de Clientes 3.0.16, revisión 1 | [Descargar ZIP con la guía incluida](https://github.com/carlinbarroso/EpsilonMigradorClientes-Descargas/releases/download/v3.0.16-rev1/EpsilonMigradorClientes-3.0.16-rev1-doc1.zip) | [Guía de uso y notas de la revisión 1](https://github.com/carlinbarroso/EpsilonMigradorClientes-Descargas/releases/tag/v3.0.16-rev1) |

Para actualizar Epsilon, cerralo en todos los puestos, respaldá la instalación y extraé el autoextraíble en una carpeta temporal. Conservá tus datos, configuración y licencias.

## Asistente TPS 3.0.16.1

Esta actualización del asistente permite convertir los TPS reconocidos aunque el lote contenga tablas pendientes. Al convertir, el operador recibe una advertencia con los nombres de los archivos que quedarán fuera y debe confirmar la operación. El asistente valida las salidas, copia los TPS compatibles e identifica los pendientes en `InformeTPS.txt`.

- [Instrucciones de uso](AsistenteTPS/LEEME.txt)
- [Código fuente, compilación y notas de versión](AsistenteTPS/README.md)

Para usar AsistenteTPS por separado, extraé todo el ZIP en una misma carpeta y ejecutá `AsistenteTPS.exe`. El perfil permite detección automática y selección de copias registradas de `Epsilon_63.dct`, `Epsilon_64.dct` y `Epsilon_6B.dct`. El destino es el esquema de `Epsilon_65.dct`. El ZIP incluye instrucciones en `LEEME.txt`.

## Epsilon Migrador de Clientes 3.0.16, revisión 1

Usá el Migrador para actualizar los TPS de un puesto cliente a Epsilon 3.0.16. Extraé todo el ZIP en una carpeta propia y abrí `EpsilonMigradorClientes.exe`. La revisión 1 advierte qué TPS quedarán pendientes y pide confirmación antes de una conversión parcial.

## Facturación

La facturación con Bit7 requiere la licencia y el registro de sus componentes en cada instalación. Los paquetes públicos excluyen licencias y datos de clientes.

## Huellas SHA-256

| Archivo | SHA-256 |
| --- | --- |
| `Epsilon_3.0.16.exe` | `3701c14e55de1c3242d5c7b1b8974da2ecb00c03f053a35bac2161712dad4b00` |
| `AsistenteTPS_3.0.16.1-doc1.zip` | `ce5e85d87143757947caade68f3604e1392c1a5f1a962754842535714dd8b03f` |
| `EpsilonMigradorClientes-3.0.16-rev1-doc1.zip` | `e5b2183a13a495727bc8fc7fb317e1db766070e207b69fd74b87cbc2134e0715` |
