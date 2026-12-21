using UnityEngine;

namespace Game.Varginha
{
    /// <summary>
    /// Gerencia suspensão e retorno do aplicativo em Android/iOS (chamadas, troca de app, tela bloqueada).
    /// Limpa entradas touch presas, encerra hitstops pendentes com segurança, pausa o áudio
    /// e garante persistência de PlayerPrefs antes de o SO suspender o processo.
    /// </summary>
    [DefaultExecutionOrder(-25000)]
    public sealed class VarginhaAppLifecycleHandler : MonoBehaviour
    {
        public static VarginhaAppLifecycleHandler Instance { get; private set; }

        private bool _pausedAudioByLifecycle;
        private bool _isBackgrounded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Instance != null || FindAnyObjectByType<VarginhaAppLifecycleHandler>() != null) return;
            var host = new GameObject("CicloVida_Mobile");
            DontDestroyOnLoad(host);
            host.AddComponent<VarginhaAppLifecycleHandler>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            RestoreAudioIfOwned();
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) HandleBackgrounded();
            else HandleForegrounded();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                VarginhaTouchInputState.ClearTransientInputs();
                if (Application.isMobilePlatform) HandleBackgrounded();
            }
            else if (_isBackgrounded)
            {
                HandleForegrounded();
            }
        }

        private void OnApplicationQuit()
        {
            VarginhaTouchInputState.ClearTransientInputs();
            RestoreAudioIfOwned();
            PlayerPrefs.Save();
        }

        private void HandleBackgrounded()
        {
            if (_isBackgrounded) return;
            _isBackgrounded = true;

            VarginhaTouchInputState.ClearTransientInputs();

            var player = EdelzioTopDownController.Instance;
            if (player != null)
            {
                player.GetComponent<VarginhaPlayerAttack>()?.EndHitstopForModal();
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null && !player.IsScriptedMotion)
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }

            if (Application.isMobilePlatform || VarginhaTouchInputState.IsTouchHudVisible)
            {
                var hud = VarginhaGameHUD.Instance;
                if (hud != null
                    && hud.IsGameplayVisible
                    && !hud.IsPaused
                    && !hud.IsDialogueOpen
                    && !hud.IsInventoryOpen
                    && !hud.IsVictoryOpen
                    && !hud.IsGameOver
                    && !VarginhaMainMenu.IsOpen
                    && !VarginhaTravelCinematic.IsTravelling)
                {
                    hud.TogglePause();
                }
            }

            if (!AudioListener.pause)
            {
                AudioListener.pause = true;
                _pausedAudioByLifecycle = true;
            }

            PlayerPrefs.Save();
        }

        private void HandleForegrounded()
        {
            _isBackgrounded = false;
            VarginhaTouchInputState.ClearTransientInputs();
            RestoreAudioIfOwned();
        }

        private void RestoreAudioIfOwned()
        {
            if (!_pausedAudioByLifecycle) return;
            AudioListener.pause = false;
            _pausedAudioByLifecycle = false;
        }
    }
}
