# Switchio

[![CI](https://github.com/luishumelino/Switchio/actions/workflows/ci.yml/badge.svg)](https://github.com/luishumelino/Switchio/actions/workflows/ci.yml)
[![Licença: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Plataforma](https://img.shields.io/badge/Platform-Windows%2011-0078D4)
![.NET](https://img.shields.io/badge/.NET-8.0%20LTS-512BD4)

[English](README.md) | **Português (Brasil)**

**Switchio** é um utilitário nativo e leve para **Windows 11** criado para trocar suas **saídas de áudio e microfones padrão** do sistema instantaneamente por meio de **atalhos globais de teclado ilimitados (hotkeys)**.

Por exemplo: associe `Ctrl + 0` ao seu fone de ouvido, `Ctrl + 1` ao alto-falante do monitor, `Ctrl + Shift + 1` ao microfone de mesa, `Ctrl + Shift + 2` ao microfone do headset e quantos outros atalhos desejar para todos os dispositivos conectados.

---

## Funcionalidades

- **Detecção Automática de Saídas e Microfones**: Descobre automaticamente todas as saídas de áudio (`eRender`) e microfones (`eCapture`) via Windows Core Audio API (`IMMDeviceEnumerator`) e atualiza as listas ao vivo (`IMMNotificationClient`) quando dispositivos são conectados, desconectados, habilitados, desabilitados ou trocados fora do app.
- **Hotkeys Globais Ilimitadas**: Configure quantos atalhos globais quiser tanto para **Dispositivos de saída** quanto para **Dispositivos de entrada** usando `RegisterHotKey` do Win32. Os vínculos são salvos pelo ID do dispositivo no Windows para que fones e microfones USB/Bluetooth mantenham seus atalhos ao reconectar.
- **Gravador Interativo de Atalhos e Proteção contra Conflitos**: Clique na caixa de atalho de qualquer dispositivo e pressione a combinação desejada. O Switchio impede atalhos duplicados entre saídas e microfones e avisa se o Windows relatar conflito com outro aplicativo.
- **Visual Nativo do Windows 11**: Desenvolvido em WPF com `WPF-UI` (Fluent Design), efeito Mica, cantos arredondados e acompanhamento automático do tema Claro/Escuro/Alto Contraste do sistema.
- **Notificação OSD Discreta**: Aviso flutuante opcional no canto inferior direito confirmando a nova saída ou microfone ativo sem roubar o foco de jogos ou aplicativos em tela cheia.
- **Troca do Dispositivo de Comunicação Padrão**: Opção para atualizar simultaneamente o dispositivo padrão de comunicação (`eCommunications`) usado por Discord, Teams e chamadas de voz.
- **Bandeja do Sistema (System Tray)**: Menu rápido para trocar saídas de áudio e microfones, pausar/reativar hotkeys, abrir a janela ou encerrar o aplicativo de fato.
- **Instância Única**: Abrir o executável novamente traz a janela já em execução para primeiro plano.
- **Interface Bilíngue (PT-BR / EN)**: Alterne ao vivo entre Português (Brasil), English ou detecção automática pelo idioma do Windows.

---

## Requisitos

- **Sistema Operacional**: Windows 11 (64 bits)
- **SDK (apenas para compilar do código-fonte)**: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

---

## Como Usar

1. Abra o **Switchio**. Todos os dispositivos ativos aparecem listados automaticamente nas abas **Dispositivos de saída** e **Dispositivos de entrada**.
2. Clique no campo de atalho ao lado da saída ou microfone desejado (**Clique para gravar atalho**) e pressione a combinação desejada, como `Ctrl + 0` ou `Ctrl + Alt + 1`.
   - Pressione **Esc** para cancelar a gravação.
   - Pressione **Backspace** / **Delete** ou clique no ícone **×** para remover o atalho.
3. Pressione o atalho em qualquer lugar do Windows — mesmo minimizado na bandeja ou dentro de outro programa — para trocar a saída de áudio ou o microfone imediatamente.
4. Você também pode clicar em **Definir padrão** ou trocar pelo menu do ícone na bandeja do sistema.

---

## Configurações

Todas as alterações feitas na aba **Configurações** são salvas automaticamente em `%APPDATA%\Switchio\settings.json`:

| Opção | Descrição | Padrão |
| --- | --- | --- |
| **Iniciar automaticamente com o Windows** | Adiciona/remove o Switchio em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (sem exigir administrador). | Desativado |
| **Iniciar minimizado** | Inicia silenciosamente na bandeja do sistema mantendo os atalhos globais ativos. | Desativado |
| **Ao fechar a janela** | Escolhe entre **Minimizar para a bandeja do sistema** ou **Fechar o programa**. | Minimizar para a bandeja |
| **Idioma** | **Automático (idioma do Windows)**, **Português (Brasil)** ou **English**. | Automático |
| **Desabilitar hotkeys** | Suspende temporariamente todos os atalhos globais sem apagar os atalhos salvos. | Desativado |
| **Mostrar notificação ao trocar** | Exibe um aviso discreto no estilo Windows 11 ao trocar saídas de áudio ou microfones por atalho. | Ativado |
| **Trocar também dispositivo de Comunicação Padrão** | Atualiza também `eCommunications` junto com `eConsole` e `eMultimedia`. | Ativado |
| **Mostrar dispositivos desabilitados** | Exibe saídas e microfones desabilitados nas configurações de Som do Windows. | Desativado |
| **Mostrar dispositivos desconectados** | Exibe saídas/microfones desconectados e dispositivos lembrados com atalhos salvos. | Desativado |

---

## Arquitetura

```text
Switchio/
├── .github/
│   ├── ISSUE_TEMPLATE/         # Templates de bug report e feature request
│   └── workflows/              # Workflows de CI e Release no GitHub Actions
├── src/
│   ├── Switchio.Core/          # Modelos, persistência JSON, filtros, localização e coordenador
│   ├── Switchio.Windows/       # Core Audio COM, IPolicyConfig, hotkeys Win32, inicialização e instância única
│   └── Switchio.App/           # Interface WPF Windows 11 (WPF-UI Fluent + MVVM) e System Tray
├── tests/
│   └── Switchio.Core.Tests/    # Testes unitários xUnit para domínio, hotkeys, filtros, persistência e idioma
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE
└── Switchio.sln
```

---

## Compilando do Código-Fonte

No **Windows 11** com o [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) instalado:

```powershell
# Restaurar e compilar toda a solução
dotnet restore Switchio.sln
dotnet build Switchio.sln --configuration Release

# Executar o aplicativo WPF
dotnet run --project src/Switchio.App/Switchio.App.csproj --configuration Release

# Executar testes unitários
dotnet test tests/Switchio.Core.Tests/Switchio.Core.Tests.csproj --configuration Release
```

### Gerando Executável Único Portátil

```powershell
dotnet publish src/Switchio.App/Switchio.App.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish/win-x64
```

O comando gera `publish/win-x64/Switchio.exe`, pronto para executar no Windows 11 sem necessidade de instalar o runtime .NET previamente.

---

## Contribuições

Contribuições são muito bem-vindas! Consulte [CONTRIBUTING.md](CONTRIBUTING.md) e o [Código de Conduta](CODE_OF_CONDUCT.md) antes de abrir um Pull Request.

## Licença

Distribuído sob a [Licença MIT](LICENSE).
