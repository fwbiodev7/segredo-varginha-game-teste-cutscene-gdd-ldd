# Guia de Port Mobile (Android & iOS) — O Segredo de Varginha

> **Versão do projeto:** Versão Oficial (`segredo-varginha-game-teste-cutscene-gdd-ldd` — 14 capítulos / 19 cenas)  
> **Engine:** Unity `6000.6.0f1` | URP `17.6.0` | Input System `1.20.0` | uGUI `2.6.0`  
> **Compatibilidade:** 100% aditivo e retrocompatível com Desktop (Teclado/Mouse/Gamepad) e com a suíte PlayMode existente.

---

## 1. O Que Foi Implementado Neste PR

Todas as mudanças foram isoladas em `Assets/Scripts/Game/Varginha/Mobile/` e integradas cirurgicamente aos pontos centrais de input, HUD e câmera, sem quebrar fluxos de PC ou testes automatizados.

### Novos Arquivos (`Assets/Scripts/Game/Varginha/Mobile/`)
- **`VarginhaMobilePerformanceBootstrap.cs`**: executado em `BeforeSceneLoad` sob `#if UNITY_ANDROID || UNITY_IOS`. Define `QualitySettings.vSyncCount = 0`, `Application.targetFrameRate = 60`, `Time.fixedDeltaTime = 1f / 60f` (alinhado aos 60 Hz mobile para eliminar micro-stutter de física) e `Screen.sleepTimeout = SleepTimeout.NeverSleep`.
- **`VarginhaAppLifecycleHandler.cs`**: singleton persistente (`DontDestroyOnLoad`) que trata `OnApplicationPause`, `OnApplicationFocus` e `OnApplicationQuit`. Ao ir para segundo plano: limpa inputs touch ativos, encerra hitstops via `VarginhaPlayerAttack.EndHitstopForModal()`, zera a velocidade do `Rigidbody2D`, pausa o jogo com segurança, pausa o `AudioListener` e executa `PlayerPrefs.Save()`.
- **`VarginhaTouchInputState.cs`**: camada estática sem alocação que centraliza o vetor analógico do joystick (`Move`, deadzone `0.15`, auto-run acima de `0.78`), direção/mira opcional (`Aim` / `WorldAimOverride`), pulsos de botões (`Attack`, `Dodge`, `Interact`, `AllyCommand`, `CarInteract`, `Flashlight`, `Inventory`, `Journal`, `Pause`, `Cancel`) e seleção de slots da hotbar.
- **`SafeAreaFitter.cs`**: componente `RectTransform` que adapta automaticamente as âncoras ao `Screen.safeArea` em tempo real (suportando notch, Dynamic Island, câmeras punch-hole e barras de gesto).
- **`VarginhaTouchHUD.cs`**: HUD uGUI instanciada em runtime (`Screen Space - Overlay`, `CanvasScaler` `Scale With Screen Size` `1280x720`, `Match = 0.5`, `sortingOrder = 500` abaixo da mochila modal). Inclui:
  - Garantia automática de `EventSystem` com `InputSystemUIInputModule` (desativando `StandaloneInputModule` se existir, evitando erros sob `activeInputHandler: 1`).
  - **Joystick virtual flutuante** no quadrante inferior esquerdo com feedback visual de corrida automática.
  - **Botões de ação >= 48 dp** no quadrante direito: **Atacar** (suporta tap com combo buffer e hold), **Esquiva** (com contador de cooldown), **Examinar / Fusca / Avançar** (contextual para objetos próximos e diálogos), **Especial / Aluno** (visível quando há aliados ativos) e **Lanterna** (visível quando equipada).
  - **Barra superior direita**: botões **Mochila** e **Pausa**.
  - **Hotbar tocável** (6 slots >= 48 dp) na base central dentro do `SafeArea`.
  - Ativado automaticamente em `Application.isMobilePlatform || Touchscreen.current != null`, com modo de preview no Editor (`VarginhaTouchHUD.SetEditorPreviewEnabled(true)`).

### Arquivos Existentes Atualizados
- **`ProjectSettings/ProjectSettings.asset`**:
  - `productName` atualizado de `Template 2D Kit` para `O Segredo de Varginha`.
  - Orientação travada em Landscape (`allowedAutorotateToPortrait: 0`, `allowedAutorotateToPortraitUpsideDown: 0`, mantendo `LandscapeLeft: 1` e `LandscapeRight: 1`).
  - Mantidos `IL2CPP`, `ARM64`, `AndroidMinSdkVersion: 26`, `iOSTargetOSVersionString: 15.0`, `androidRenderOutsideSafeArea: 1` e `androidUseSwappy: 1`.
- **`VarginhaInputBindings.cs` e `VarginhaInputRuntime.cs`**: leitura aditiva de `VarginhaTouchInputState` em `IsPressed`, `WasPressedThisFrame`, `Move`, `Aim`, `CarPressed`, `FlashlightPressed`, `InventoryPressed`, `JournalPressed`, `PausePressed` e `CancelPressed`, além de reset automático em `Shutdown()`/`Reset()`.
- **`VarginhaCombatCursor.cs` e `VarginhaPhase3Controller.cs`**: fallback completo de mira sem mouse quando em modo touch (`WorldAimPosition` segue `FacingDirection` para orientar `EdelzioFlashlight` e o comando de aliado usa o auto-aim inteligente nativo de `VarginhaStudentAllySquad.TryInvokeAttack(null)` sem alterar cursor do sistema).
- **`VarginhaGameHUD.cs`**: adicionados `SelectedSlot` e `SelectHotbarSlot(int, bool)`; suprimida a faixa inferior IMGUI (`GameplayBottomInset = 0`) apenas quando `VarginhaTouchInputState.IsTouchHudVisible` está ativo.
- **`CameraFollow2D.cs`**: preserva `camera.rect = new Rect(0, 0, 1, 1)` em modo mobile/touch HUD, evitando compressão do campo de visão vertical em telas `19.5:9` e `20:9`.

---

## 2. Como Testar no Unity Device Simulator

O Unity `6000.6.0f1` já possui o **Device Simulator** integrado na janela Game View:

1. Abra o projeto no Unity Editor `6000.6.0f1`.
2. Na barra superior da aba **Game**, troque o seletor de modo de **Game** para **Simulator**.
3. Escolha um dispositivo de referência e confirme que a orientação está em **Landscape**:
   - **Apple iPhone 15 Pro / 16 Pro** (`19.5:9` — valida Dynamic Island + Home Indicator via `SafeAreaFitter`).
   - **Samsung Galaxy S23 / Pixel 7** (`19.5:9` / `20:9` — valida câmera sem recorte inferior e ergonomia lateral).
   - **Apple iPad (9ª/10ª geração)** (`4:3` — valida espaçamento de botões e enquadramento horizontal).
4. Entre em **Play Mode** a partir de `Menu_MisterioDeVarginha` (ou diretamente em `Ato1_Fase1_O_Caso_de_Varginha`).
5. **Ativar preview do HUD Touch sem tela sensível ao toque no PC:**
   - No Device Simulator, o Unity simula `Touchscreen.current` automaticamente ao tocar na tela simulada.
   - Se quiser forçar a exibição do HUD touch mesmo usando a janela Game comum (sem Simulator), chame em um script de teste ou console/eval:
     ```csharp
     Game.Varginha.VarginhaTouchHUD.SetEditorPreviewEnabled(true);
     ```
     *(A preferência é salva em `PlayerPrefs`; passe `false` para voltar ao comportamento automático.)*
6. **Checklist rápido de validação no Simulator:**
   - [ ] Joystick esquerdo move Edelzio em 8 direções e muda o knob para dourado ao entrar em corrida automática (`> 78%`).
   - [ ] Botão **ATACAR** executa o combo de 3 golpes (tap ritmado e segurar).
   - [ ] Botão **EXAMINAR / FUSCA** aparece ao se aproximar de props e vira **AVANÇAR** durante diálogos.
   - [ ] Hotbar inferior abre a Mochila no slot `1` e alterna a Lanterna no slot `6`.
   - [ ] Nenhum botão fica cortado por notch, câmera frontal ou barra de gestos.
   - [ ] Ao pressionar qualquer tecla do teclado no Desktop (fora do preview forçado), os controles de PC funcionam normalmente.

---

## 3. Passo a Passo para Build e Publicação

### 3.1 Android (APK de Teste & AAB para Google Play)

1. **Instalar módulo Android:** no Unity Hub, certifique-se de que a instalação `6000.6.0f1` possui **Android Build Support** + **OpenJDK** + **Android SDK & NDK Tools**.
2. **Trocar plataforma:** acesse `File > Build Profiles`, selecione **Android** e clique em **Switch Profile**.
3. **Conferir Player Settings (`Edit > Project Settings > Player > Android`):**
   - **Company Name:** substituir `DefaultCompany` pelo nome do estúdio/equipe.
   - **Package Name (`Identification > Override Default Package Name`):** definir um identificador único em DNS reverso (ex.: `com.equipe.segredodevarginha`).
   - **Version / Bundle Version Code:** incrementar `Bundle Version Code` a cada upload.
   - **Minimum API Level:** `Android 8.0 'Oreo' (API level 26)` *(já configurado)*.
   - **Target API Level:** `Automatic (highest installed)` — para publicar na Google Play, confirmar SDK **API 35+** instalado.
   - **Scripting Backend:** `IL2CPP` *(já configurado)*.
   - **Target Architectures:** marcar **ARM64** *(já configurado; ARMv7 opcional apenas para aparelhos muito antigos)*.
   - **Graphics APIs:** manter **Vulkan** e **OpenGLES3** (não incluir OpenGLES2, pois o projeto usa Color Space `Linear`).
   - **Orientation:** `Auto Rotation` com apenas **Landscape Left** e **Landscape Right** marcados *(já configurado)*.
4. **Assinatura (`Publishing Settings > Keystore Manager`):**
   - Criar uma Keystore (`.keystore`) segura fora do repositório Git (nunca commitar senhas ou `.keystore`).
   - Configurar `Keystore` e `Key Alias` antes de gerar a build de distribuição.
5. **Gerar build:**
   - **Teste local / Feira Técnica:** deixar **Build App Bundle (Google Play)** desmarcado -> **Build** gera `.apk` instalável via `adb install` ou USB.
   - **Publicação Google Play:** marcar **Build App Bundle (Google Play)** -> **Build** gera `.aab` pronto para upload na Play Console (faixa de Teste Interno -> Teste Fechado -> Produção).

### 3.2 iOS (Xcode & TestFlight / App Store)

> **Pré-requisito:** macOS com Xcode atualizado e conta Apple Developer Program para distribuição em dispositivo físico / App Store.

1. **Instalar módulo iOS:** no Unity Hub, adicionar **iOS Build Support** à versão `6000.6.0f1`.
2. **Trocar plataforma:** `File > Build Profiles > iOS > Switch Profile`.
3. **Conferir Player Settings (`Edit > Project Settings > Player > iOS`):**
   - **Bundle Identifier:** ex.: `com.equipe.segredodevarginha`.
   - **Target minimum iOS Version:** `15.0` *(já configurado)*.
   - **Scripting Backend:** `IL2CPP`, **Architecture:** `ARM64`.
   - **Graphics API:** **Metal** (padrão).
   - **Orientation:** apenas **Landscape Left** e **Landscape Right** *(já configurado)*.
4. **Exportar projeto Xcode:** clicar em **Build** e escolher uma pasta de saída fora de `Assets/`.
5. **Compilar e publicar no Xcode:**
   - Abrir `Unity-iPhone.xcodeproj` (ou `.xcworkspace` se houver CocoaPods).
   - Em **Signing & Capabilities**, selecionar seu **Team** e habilitar **Automatically manage signing**.
   - Para testar no iPhone/iPad: selecionar o aparelho via USB e rodar **Product > Run**.
   - Para distribuir: selecionar **Any iOS Device (arm64)** -> **Product > Archive** -> **Distribute App > App Store Connect** (TestFlight e App Store).

---

## 4. Roadmap de Otimizações Futuras (Pós-MVP Mobile)

Este PR estabelece a base jogável em Android/iOS sem alterar a estética ou quebrar cenas existentes. Os próximos passos recomendados para atingir 60 FPS estáveis em aparelhos intermediários e reduzir o tamanho final do pacote são:

1. **Migração completa de `OnGUI` para uGUI (Alta Prioridade):**
   - Migrar `VarginhaMainMenu`, `VarginhaGameHUD` (barras de vida/sanidade, caixa de diálogo com *tap-to-advance* em qualquer área, dicas do Rodrigo, Pause e Vitória), `VarginhaNotebookQuiz` (layout adaptado para telas de 6" sem sidebar comprimida) e `VarginhaTravelCinematic` (`384x216` via `RawImage` com *integer scaling* em Canvas Overlay).
   - Eliminar `OnGUI` zera passagens duplicadas de layout/repaint por frame e remove alocações de GC em combate.
2. **Conversão de Shaders para URP HLSL + SRP Batcher (Alta Prioridade):**
   - Converter `Assets/Resources/Varginha/WorldDarkness.shader`, `FlashlightBeam.shader` e `OriginalSceneryTone.shader` de `CGPROGRAM`/`UnityCG.cginc` para `HLSLPROGRAM` (`Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl`) com `CBUFFER_START(UnityPerMaterial)` e precisão `half`.
   - Em `VarginhaDarkness.cs`, cachear `Shader.PropertyToID` e reduzir `_Distances` (ou usar textura 1D `R16`) para diminuir o custo de fill-rate em telas 1080p+/1440p.
3. **Iluminação Difusa (`VarginhaSoftLighting`) & Lanterna (`EdelzioFlashlight`) (Alta Prioridade):**
   - Pré-assar o mapa de luz difusa de `VarginhaSoftLighting.Build(...)` no Editor (ASTC 6x6, `Read/Write = false`) ou baixar PPU / rodar fora da thread principal com `_texture.Apply(false, true)`, eliminando travamentos no carregamento de cenas em CPUs ARM.
   - Em `EdelzioFlashlight.cs`, criar Layer dedicada para oclusores (eliminando `GetComponentInParent` dentro do loop de 81 raycasts), reduzir para `32–40` raios em mobile e atualizar a malha apenas quando houver deslocamento ou rotação.
4. **Zero GC em Runtime & Higiene de `Assets/Resources/` (Média Prioridade):**
   - Substituir `Physics2D.OverlapCircleAll` em `EdelzioTopDownController.ScanInteractables()` por buffer pré-alocado (`ContactFilter2D` + `Collider2D[]`) e trocar `Object.FindObjectsByType` recorrente por listas estáticas mantidas em `OnEnable`/`OnDisable`.
   - Aplicar `ObjectPool<SpriteRenderer>` para VFX transitórios (poeira de esquiva, impactos de soco, ichor).
   - Mover texturas de debug/montagem e revisões legadas para fora de `Assets/Resources/Varginha/` e criar `SpriteAtlas V2` por capítulo (`Tight Packing = false`, `Allow Rotation = false`, `Filter Mode = Point`, `Mip Maps = false`).
5. **Perfil de Qualidade Mobile & Adaptive Performance (Média Prioridade):**
   - Criar perfil `Mobile_Pixel2D` em `QualitySettings.asset` com `anisotropicTextures = 0` e `antiAliasing = 0`.
   - Adicionar o pacote `com.unity.adaptiveperformance` para reduzir dinamicamente raios da lanterna, partículas e framerate alvo (60 -> 45 -> 30 FPS) sob alerta térmico.
   - Expandir `Assets/Tests/PlayMode/` com testes dedicados a `VarginhaTouchInputState`, `SafeAreaFitter` e `VarginhaAppLifecycleHandler` (incluindo pausa durante hitstop).
