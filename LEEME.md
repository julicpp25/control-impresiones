# Prototipo: captura y análisis de impresiones

Qué hace: recibe un PDF, detecta qué páginas tienen color y cuáles son blanco y negro, y calcula el precio (como está / solo B/N).
Importante: **este código no fue compilado ni probado todavía**. Es normal que haya que corregir algún detalle en la primera prueba.

## 1. Obtener el .exe

**Opción A: GitHub Actions (sin instalar nada)**
1. Sube esta carpeta a un repositorio de GitHub (el archivo `.csproj` debe quedar en la raíz).
2. Ve a la pestaña Actions, abre `build-exe` y espera a que termine (o usa "Run workflow").
3. Descarga el artefacto `prototipo-exe`: dentro está `ControlImpresiones.exe`.

**Opción B: en un PC con Windows**
1. Instala el SDK de .NET 8.
2. En esta carpeta: `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish`

Si falla al compilar, copia el mensaje de error completo y me lo mandas.

## 2. Prueba 1: análisis de un PDF (la más segura)

1. Prepara un PDF de prueba con páginas a color y páginas en blanco y negro.
2. En una consola: `ControlImpresiones.exe "C:\ruta\prueba.pdf"`
3. Debe mostrar el % de color de cada página, el tipo y los dos precios.

La primera vez se crea `config.json` junto al .exe. Ahí se cambian precios y umbrales (los precios de ejemplo son S/ 0.20 B/N, S/ 0.50 color ligero, S/ 1.00 color completo).

## 3. Prueba 2: captura desde una impresora (experimental)

1. Ejecuta `crear-impresora-virtual.ps1` como Administrador.
2. Abre `ControlImpresiones.exe` sin argumentos: queda vigilando `C:\CapturaImpresion\entrada`.
3. Desde Word o un PDF, imprime hacia la impresora **"Captura Impresion"**.
4. El programa debe analizar el documento y mostrar el precio.

Si esta captura no funciona (por ejemplo, no aparece el PDF, se sobrescribe o pide nombre de archivo), dime qué viste y probamos otro método.

## Qué necesito que me cuentes tras probar

- ¿Compiló? Si no, el error.
- Prueba 1: ¿los % de color y los tipos de página coinciden con lo que esperabas?
- Prueba 2: ¿cayó el PDF en la carpeta y fue analizado?
