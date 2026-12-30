# Asistente TPS 3.0.16.2

El asistente comprueba y convierte archivos TopSpeed para Epsilon 3.0.16. El perfil de destino usa el esquema de `Epsilon_65.dct`.

## Aplicar los TPS convertidos

Al finalizar una conversión, el aviso **Copias listas para aplicar** muestra la ruta exacta de las copias validadas. Usá **Abrir carpeta de resultados** para revisar los archivos y `InformeTPS.txt`.

Para instalar los TPS convertidos en la carpeta de origen, pulsá **Sobrescribir TPS de origen** y confirmá la lista. El asistente verifica las huellas y respalda los originales antes de reemplazarlos. Pulsá **Analizar** otra vez para verificar la compatibilidad en la carpeta de origen.

## Conversión parcial

Si el análisis identifica TPS con migración disponible y TPS del catálogo que quedan pendientes, el botón **Convertir** queda habilitado. El asistente muestra la advertencia y pide confirmación antes de preparar los resultados. Si el operador rechaza la operación, vuelve al informe del análisis.

Al confirmar, los TPS reconocidos se convierten y los que ya son compatibles se copian. El asistente valida cada archivo de salida. El informe documenta los pendientes y `VersionTPS.xml` marca la salida como parcial. Los fallos de lectura impiden la conversión del lote.

**Ofertas y retiros.** `Ofertas.tps` y `Retiros.tps` son prescindibles y pueden quedar sin migrar. Si corresponde retirarlos, el operador los elimina manualmente en cada instalación.

## Compilar en Windows

Desde esta carpeta, usá el compilador de .NET Framework con destino x86. El asistente usa Windows Forms y los motores Clarion que acompañan la distribución.

```powershell
& "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Xml.Linq.dll /out:AsistenteTPS.exe AsistenteTPS.cs
```

Colocá el ejecutable compilado junto a `PerfilTPS.xml`, `ComprobarTPS.exe`, `ActualizarTPS.exe`, `ClaRUN.dll` y `ClaTPS.dll`. El ZIP de la publicación incluye todos los componentes necesarios para el operador.

## Archivos

- [Instrucciones de uso](LEEME.txt)
- [Código del asistente](AsistenteTPS.cs)
- [Perfil de conversión](PerfilTPS.xml)
- [Notas de Asistente TPS 3.0.16.2](NOTAS-3.0.16.2.md)
- [Notas de Asistente TPS 3.0.16.1](NOTAS-3.0.16.1.md)
