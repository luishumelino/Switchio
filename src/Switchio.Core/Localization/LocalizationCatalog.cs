using System.Globalization;
using Switchio.Core.Models;

namespace Switchio.Core.Localization;

/// <summary>
/// Holds full bilingual UI string tables for English (en-US) and Portuguese Brazil (pt-BR).
/// </summary>
public static class LocalizationCatalog
{
    public const string EnglishCulture = "en-US";
    public const string PortugueseBrazilCulture = "pt-BR";

    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["App.Name"] = "Switchio",

        ["Nav.Playback"] = "Output Devices",
        ["Nav.Capture"] = "Input Devices",
        ["Nav.Settings"] = "Settings",
        ["Nav.CurrentOutput"] = "Current output",
        ["Nav.CurrentInput"] = "Current input device",
        ["Nav.NoneActive"] = "No active device",
        ["Nav.HotkeysActive"] = "Hotkeys active",
        ["Nav.HotkeysPaused"] = "Hotkeys disabled",

        ["Devices.PlaybackTitle"] = "Output devices",
        ["Devices.PlaybackSubtitle"] = "Assign unlimited global keyboard shortcuts to switch your default Windows playback device instantaneously.",
        ["Devices.PlaybackSearchPlaceholder"] = "Search output devices or shortcuts...",
        ["Devices.PlaybackEmptyTitle"] = "No output devices match the current filters",
        ["Devices.PlaybackEmptySubtitle"] = "Connect an audio output device or enable disabled/disconnected device visibility in Settings.",

        ["Devices.CaptureTitle"] = "Input devices",
        ["Devices.CaptureSubtitle"] = "Assign unlimited global keyboard shortcuts to switch your default Windows input device (microphone) instantaneously.",
        ["Devices.CaptureSearchPlaceholder"] = "Search input devices or shortcuts...",
        ["Devices.CaptureEmptyTitle"] = "No input devices match the current filters",
        ["Devices.CaptureEmptySubtitle"] = "Connect a microphone or input device, or enable disabled/disconnected device visibility in Settings.",

        ["Devices.Refresh"] = "Refresh",
        ["Devices.HotkeysDisabledBannerTitle"] = "Global hotkeys are disabled",
        ["Devices.HotkeysDisabledBannerMessage"] = "Your saved shortcuts will not trigger until you re-enable hotkeys.",
        ["Devices.EnableHotkeys"] = "Re-enable hotkeys",
        ["Devices.BadgeDefault"] = "Default",
        ["Devices.BadgeCommunications"] = "Comms",
        ["Devices.BadgeActive"] = "Ready",
        ["Devices.BadgeDisabled"] = "Disabled",
        ["Devices.BadgeUnplugged"] = "Disconnected",
        ["Devices.BadgeNotPresent"] = "Not connected",
        ["Devices.SwitchButton"] = "Set as default",
        ["Devices.ActiveButton"] = "Active",
        ["Devices.HotkeyPlaceholder"] = "Click to record shortcut",
        ["Devices.HotkeyRecording"] = "Press keys (Esc cancels)...",
        ["Devices.HotkeyClearTooltip"] = "Remove shortcut",
        ["Devices.HotkeyInvalidHint"] = "Use at least one modifier key (Ctrl, Alt, Shift, Win) or F13–F24.",
        ["Devices.ConflictInAppTitle"] = "Shortcut already in use",
        ["Devices.ConflictInAppMessage"] = "{0} is already assigned to \"{1}\". Clear it there or choose another combination.",
        ["Devices.ConflictSystemTitle"] = "Windows shortcut conflict",
        ["Devices.ConflictSystemMessage"] = "Windows could not register {0} (error {1}). Another application is already using this shortcut.",
        ["Devices.DeviceOsConflictBadge"] = "Already registered by another app (Win32 error {0})",
        ["Devices.RememberedDeviceHint"] = "Saved shortcut remembered from a previous connection",

        ["Settings.Title"] = "Settings",
        ["Settings.Subtitle"] = "Customize startup behavior, device visibility, tray behavior, notifications, and language.",
        ["Settings.SectionGeneral"] = "General & Behavior",
        ["Settings.StartWithWindowsTitle"] = "Start automatically with Windows",
        ["Settings.StartWithWindowsDesc"] = "Launch Switchio automatically when you sign in to Windows.",
        ["Settings.StartMinimizedTitle"] = "Start minimized",
        ["Settings.StartMinimizedDesc"] = "Start silently in the system tray without opening the main window.",
        ["Settings.CloseBehaviorTitle"] = "When closing the window",
        ["Settings.CloseBehaviorDesc"] = "Choose whether clicking the close button minimizes to the system tray or exits Switchio.",
        ["Settings.CloseMinimizeToTray"] = "Minimize to system tray",
        ["Settings.CloseExitApp"] = "Exit application",
        ["Settings.LanguageTitle"] = "Language",
        ["Settings.LanguageDesc"] = "Select the interface language or follow the Windows display language.",
        ["Settings.LanguageAuto"] = "Auto (Windows language)",
        ["Settings.LanguagePortuguese"] = "Português (Brasil)",
        ["Settings.LanguageEnglish"] = "English",

        ["Settings.SectionAudioHotkeys"] = "Hotkeys & Audio Switching",
        ["Settings.DisableHotkeysTitle"] = "Disable global hotkeys",
        ["Settings.DisableHotkeysDesc"] = "Temporarily suspend all global keyboard shortcuts without deleting your bindings.",
        ["Settings.ShowNotificationTitle"] = "Show switch notification",
        ["Settings.ShowNotificationDesc"] = "Display a discreet Windows 11 overlay when switching audio outputs or microphones via hotkey.",
        ["Settings.SwitchCommsTitle"] = "Also switch Default Communications device",
        ["Settings.SwitchCommsDesc"] = "Update the default communications output or microphone used by Discord, Teams, and voice calls.",

        ["Settings.SectionVisibility"] = "Device Visibility",
        ["Settings.ShowDisabledTitle"] = "Show disabled devices",
        ["Settings.ShowDisabledDesc"] = "Display audio outputs and microphones that are currently disabled in Windows Sound settings.",
        ["Settings.ShowDisconnectedTitle"] = "Show disconnected devices",
        ["Settings.ShowDisconnectedDesc"] = "Display unplugged outputs/microphones and remembered devices with saved hotkeys.",

        ["Settings.SectionAbout"] = "About & Configuration",
        ["Settings.AboutTitle"] = "Switchio v{0}",
        ["Settings.AboutDesc"] = "Config file: {0}",
        ["Settings.OpenConfigFolder"] = "Open config folder",

        ["Tray.Tooltip"] = "Switchio — Audio & Mic Switcher",
        ["Tray.TooltipCurrent"] = "Switchio — {0}",
        ["Tray.SectionOutputs"] = "Output Devices",
        ["Tray.SectionMicrophones"] = "Input Devices",
        ["Tray.NoActiveOutputs"] = "No active output devices",
        ["Tray.NoActiveMicrophones"] = "No active input devices",
        ["Tray.DisableHotkeys"] = "Disable hotkeys",
        ["Tray.Open"] = "Open Switchio",
        ["Tray.Exit"] = "Exit",

        ["Osd.PlaybackSwitchedTitle"] = "Audio output switched",
        ["Osd.CaptureSwitchedTitle"] = "Input device switched",
        ["Osd.PlaybackSwitchFailedTitle"] = "Could not switch audio output",
        ["Osd.CaptureSwitchFailedTitle"] = "Could not switch input device",
        ["Osd.DeviceUnavailable"] = "\"{0}\" is disconnected or disabled."
    };

    private static readonly Dictionary<string, string> PortugueseBrazil = new(StringComparer.Ordinal)
    {
        ["App.Name"] = "Switchio",

        ["Nav.Playback"] = "Dispositivos de saída",
        ["Nav.Capture"] = "Dispositivos de entrada",
        ["Nav.Settings"] = "Configurações",
        ["Nav.CurrentOutput"] = "Saída atual",
        ["Nav.CurrentInput"] = "Dispositivo de entrada atual",
        ["Nav.NoneActive"] = "Nenhum dispositivo ativo",
        ["Nav.HotkeysActive"] = "Atalhos ativos",
        ["Nav.HotkeysPaused"] = "Atalhos desabilitados",

        ["Devices.PlaybackTitle"] = "Dispositivos de saída",
        ["Devices.PlaybackSubtitle"] = "Configure atalhos globais ilimitados para trocar o dispositivo de saída padrão do Windows instantaneamente.",
        ["Devices.PlaybackSearchPlaceholder"] = "Buscar dispositivos de saída ou atalhos...",
        ["Devices.PlaybackEmptyTitle"] = "Nenhum dispositivo de saída encontrado para os filtros atuais",
        ["Devices.PlaybackEmptySubtitle"] = "Conecte uma saída de áudio ou habilite a exibição de dispositivos desabilitados/desconectados nas Configurações.",

        ["Devices.CaptureTitle"] = "Dispositivos de entrada",
        ["Devices.CaptureSubtitle"] = "Configure atalhos globais ilimitados para trocar o dispositivo de entrada (microfone) padrão do Windows instantaneamente.",
        ["Devices.CaptureSearchPlaceholder"] = "Buscar dispositivos de entrada ou atalhos...",
        ["Devices.CaptureEmptyTitle"] = "Nenhum dispositivo de entrada encontrado para os filtros atuais",
        ["Devices.CaptureEmptySubtitle"] = "Conecte um microfone ou dispositivo de entrada, ou habilite dispositivos desabilitados/desconectados nas Configurações.",

        ["Devices.Refresh"] = "Atualizar",
        ["Devices.HotkeysDisabledBannerTitle"] = "Os atalhos globais estão desabilitados",
        ["Devices.HotkeysDisabledBannerMessage"] = "Seus atalhos salvos não serão acionados até que você reative as hotkeys.",
        ["Devices.EnableHotkeys"] = "Reativar atalhos",
        ["Devices.BadgeDefault"] = "Padrão",
        ["Devices.BadgeCommunications"] = "Comunicação",
        ["Devices.BadgeActive"] = "Pronto",
        ["Devices.BadgeDisabled"] = "Desabilitado",
        ["Devices.BadgeUnplugged"] = "Desconectado",
        ["Devices.BadgeNotPresent"] = "Não conectado",
        ["Devices.SwitchButton"] = "Definir padrão",
        ["Devices.ActiveButton"] = "Ativo",
        ["Devices.HotkeyPlaceholder"] = "Clique para gravar atalho",
        ["Devices.HotkeyRecording"] = "Pressione as teclas (Esc cancela)...",
        ["Devices.HotkeyClearTooltip"] = "Remover atalho",
        ["Devices.HotkeyInvalidHint"] = "Use pelo menos uma tecla modificadora (Ctrl, Alt, Shift, Win) ou F13–F24.",
        ["Devices.ConflictInAppTitle"] = "Atalho já está em uso",
        ["Devices.ConflictInAppMessage"] = "{0} já está atribuído a \"{1}\". Remova-o lá ou escolha outra combinação.",
        ["Devices.ConflictSystemTitle"] = "Conflito de atalho no Windows",
        ["Devices.ConflictSystemMessage"] = "O Windows não pôde registrar {0} (erro {1}). Outro aplicativo já está usando este atalho.",
        ["Devices.DeviceOsConflictBadge"] = "Já registrado por outro aplicativo (erro Win32 {0})",
        ["Devices.RememberedDeviceHint"] = "Atalho salvo mantido de uma conexão anterior",

        ["Settings.Title"] = "Configurações",
        ["Settings.Subtitle"] = "Personalize a inicialização, visibilidade de dispositivos, bandeja do sistema, notificações e idioma.",
        ["Settings.SectionGeneral"] = "Geral e Comportamento",
        ["Settings.StartWithWindowsTitle"] = "Iniciar automaticamente com o Windows",
        ["Settings.StartWithWindowsDesc"] = "Abre o Switchio automaticamente ao iniciar sessão no Windows.",
        ["Settings.StartMinimizedTitle"] = "Iniciar minimizado",
        ["Settings.StartMinimizedDesc"] = "Inicia em segundo plano na bandeja do sistema sem abrir a janela principal.",
        ["Settings.CloseBehaviorTitle"] = "Ao fechar a janela",
        ["Settings.CloseBehaviorDesc"] = "Escolha se o botão fechar minimiza para a bandeja do sistema ou encerra o Switchio.",
        ["Settings.CloseMinimizeToTray"] = "Minimizar para a bandeja do sistema",
        ["Settings.CloseExitApp"] = "Fechar o programa",
        ["Settings.LanguageTitle"] = "Idioma",
        ["Settings.LanguageDesc"] = "Selecione o idioma da interface ou siga o idioma do Windows.",
        ["Settings.LanguageAuto"] = "Automático (idioma do Windows)",
        ["Settings.LanguagePortuguese"] = "Português (Brasil)",
        ["Settings.LanguageEnglish"] = "English",

        ["Settings.SectionAudioHotkeys"] = "Atalhos e Troca de Áudio",
        ["Settings.DisableHotkeysTitle"] = "Desabilitar hotkeys",
        ["Settings.DisableHotkeysDesc"] = "Suspende temporariamente todos os atalhos globais sem apagar suas configurações.",
        ["Settings.ShowNotificationTitle"] = "Mostrar notificação ao trocar",
        ["Settings.ShowNotificationDesc"] = "Exibe um aviso discreto no estilo Windows 11 ao trocar saídas de áudio ou microfones por atalho.",
        ["Settings.SwitchCommsTitle"] = "Trocar também dispositivo de Comunicação Padrão",
        ["Settings.SwitchCommsDesc"] = "Atualiza também a saída ou microfone padrão de comunicação usado por Discord, Teams e chamadas.",

        ["Settings.SectionVisibility"] = "Visibilidade de Dispositivos",
        ["Settings.ShowDisabledTitle"] = "Mostrar dispositivos desabilitados",
        ["Settings.ShowDisabledDesc"] = "Exibe saídas de áudio e microfones desabilitados nas configurações de Som do Windows.",
        ["Settings.ShowDisconnectedTitle"] = "Mostrar dispositivos desconectados",
        ["Settings.ShowDisconnectedDesc"] = "Exibe saídas/microfones desconectados e dispositivos lembrados com atalhos salvos.",

        ["Settings.SectionAbout"] = "Sobre e Configuração",
        ["Settings.AboutTitle"] = "Switchio v{0}",
        ["Settings.AboutDesc"] = "Arquivo de configuração: {0}",
        ["Settings.OpenConfigFolder"] = "Abrir pasta de configuração",

        ["Tray.Tooltip"] = "Switchio — Trocador de Áudio e Microfone",
        ["Tray.TooltipCurrent"] = "Switchio — {0}",
        ["Tray.SectionOutputs"] = "Dispositivos de saída",
        ["Tray.SectionMicrophones"] = "Dispositivos de entrada",
        ["Tray.NoActiveOutputs"] = "Nenhum dispositivo de saída ativo",
        ["Tray.NoActiveMicrophones"] = "Nenhum dispositivo de entrada ativo",
        ["Tray.DisableHotkeys"] = "Desabilitar hotkeys",
        ["Tray.Open"] = "Abrir Switchio",
        ["Tray.Exit"] = "Sair",

        ["Osd.PlaybackSwitchedTitle"] = "Saída de áudio alterada",
        ["Osd.CaptureSwitchedTitle"] = "Dispositivo de entrada alterado",
        ["Osd.PlaybackSwitchFailedTitle"] = "Não foi possível trocar a saída",
        ["Osd.CaptureSwitchFailedTitle"] = "Não foi possível trocar o dispositivo de entrada",
        ["Osd.DeviceUnavailable"] = "\"{0}\" está desconectado ou desabilitado."
    };

    public static IReadOnlyCollection<string> AllKeys => English.Keys;

    public static string ResolveCultureCode(AppLanguage language, CultureInfo? systemCulture = null)
    {
        return language switch
        {
            AppLanguage.PortugueseBrazil => PortugueseBrazilCulture,
            AppLanguage.English => EnglishCulture,
            AppLanguage.Auto => string.Equals(
                (systemCulture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName,
                "pt",
                StringComparison.OrdinalIgnoreCase)
                ? PortugueseBrazilCulture
                : EnglishCulture,
            _ => EnglishCulture
        };
    }

    public static IReadOnlyDictionary<string, string> GetStrings(string cultureCode)
    {
        return string.Equals(cultureCode, PortugueseBrazilCulture, StringComparison.OrdinalIgnoreCase)
            ? PortugueseBrazil
            : English;
    }
}
