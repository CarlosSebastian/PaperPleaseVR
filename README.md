# PaperPleaseVR — Manual de instalación y despliegue

Manual técnico para instalar, configurar y desplegar el proyecto **PaperPleaseVR** (simulador de control fronterizo en VR) en un visor **Meta Quest 2**.
Motor: **Unity 2022.3.62f3 (LTS)** · Plataforma objetivo: **Android (Meta Quest 2)**.

---

## 1. Requisitos

### Software
- **Unity 2022.3.62f3 (LTS)** (usar exactamente esta versión).
- **Android Build Support** instalado desde **Unity Hub** (incluye *Android SDK & NDK Tools* y *OpenJDK*).
- **Git**.
- Para desplegar en el visor: **Meta Quest Developer Hub (MQDH)**, **SideQuest** o **adb** (Android Platform Tools).

### Hardware
- Visor **Meta Quest 2** con **Modo Desarrollador** activado.
- PC con **Windows 10/11**.
- Cable **USB-C**.

---

## 2. Dependencias

Los paquetes se **restauran automáticamente** al abrir el proyecto (declarados en `Packages/manifest.json`):

| Paquete | Versión |
|---|---|
| Meta XR All-in-One SDK | 201.0.0 |
| OpenXR Plugin | 1.14.3 |
| XR Interaction Toolkit | 2.6.5 |
| XR Plugin Management | (incluido) |
| TextMeshPro | 3.0.7 |
| Post Processing | 3.4.0 |
| UnityMeshSimplifier | 3.1.1 |

### ⚠️ Asset de pago requerido: MegaBook
El proyecto usa **MegaBook** (asset **de pago** del Unity Asset Store) para los libros/documentos. **No está incluido en el repositorio** por licencia. Antes de abrir el proyecto:

1. Impórtalo desde el Asset Store: `Window → Package Manager → Packages: My Assets → MegaBook → Import`.
2. Debe quedar en la carpeta **`Assets/MegaBook`**.

> Sin MegaBook, el proyecto abrirá con **errores de "script faltante"** en los objetos de libros/documentos.

---

## 3. Instalación

1. **Clonar el repositorio:**
   ```bash
   git clone https://github.com/CarlosSebastian/PaperPleaseVR.git
   cd PaperPleaseVR
   ```
2. **Importar MegaBook** desde el Asset Store *(obligatorio, ver sección 2)*.
3. **Abrir en Unity:** `Unity Hub → Add → Add project from disk` → seleccionar la carpeta `PaperPleaseVR` y abrir con **Unity 2022.3.62f3**.
   - La primera apertura tarda varios minutos: Unity regenera la carpeta `Library` e importa los assets.
4. **Verificar la consola:** no deberían aparecer errores (salvo los de MegaBook si aún no lo importaste).

---

## 4. Configuración del proyecto

El proyecto ya viene configurado (`ProjectSettings/` se incluye en el repo). Valores clave para referencia (`Edit → Project Settings`):

- **Plataforma:** Android
- **Graphics API:** Vulkan · **Color Space:** Linear
- **Scripting Backend:** IL2CPP · **Architecture:** ARM64
- **Min/Target SDK:** Android API 34
- **Identificador de aplicación:** `com.utec.Proyecto_IHC`
- **XR Plug-in Management → OpenXR (pestaña Android):** activado, con *Meta Quest Support* y *Meta XR Foveation*.
- **Render Mode:** Single Pass Instanced.

---

## 5. Compilación y despliegue en Meta Quest 2

### 5.1. Preparar el visor
1. Crear una **cuenta de desarrollador de Meta** (una organización en developers.meta.com).
2. En la app **Meta Horizon** (móvil), empareja el visor → *Ajustes del dispositivo* → **Modo Desarrollador → ON**.
3. Conectar el Quest 2 al PC por **USB-C** y, dentro del visor, aceptar **"Permitir depuración USB"**.

### 5.2. Build Settings (`File → Build Settings`)
1. Seleccionar la plataforma **Android** (usar *Switch Platform* si no está activa).
2. Verificar que las escenas estén en este orden:
   - `0` — `Assets/Scenes/MainMenu.unity`
   - `1` — `Assets/Scenes/Loading.unity`
   - `2` — `Assets/Scenes/NPC_Sample.unity`
   - `3` — `Assets/Scenes/Tutorial.unity`

### 5.3. Compilar e instalar
- **Opción A (recomendada):** con el Quest conectado, pulsar **Build And Run** (compila e instala el APK directamente).
- **Opción B:** pulsar **Build** para generar el `.apk`, y luego instalarlo con:
  - **MQDH** (arrastrando el APK a la ventana del dispositivo), o
  - Terminal: `adb install PaperPleaseVR.apk`, o
  - **SideQuest**.

### 5.4. Ejecutar
En el visor: **Apps → menú de fuentes → Orígenes desconocidos → PaperPleaseVR**.

---

## 6. Solución de problemas

| Problema | Causa / solución |
|---|---|
| Errores de **"missing script"** en los libros | Falta importar **MegaBook** desde el Asset Store. |
| No compila para Android | Instalar **Android Build Support** (SDK/NDK/OpenJDK) desde Unity Hub. |
| El Quest no aparece en **Build And Run** | Activar **Modo Desarrollador** y aceptar la **depuración USB** en el visor. |
| La carpeta `Library` no está tras clonar | Es normal: Unity la **regenera sola** al abrir el proyecto. |
