# Arkon

Plugin para Revit 2027 que organiza a ribbon: você escolhe quais abas e painéis de plugins aparecem, a qualquer momento, sem reiniciar o Revit.

Abas nativas do Revit (Arquitetura, Estrutura, Gerenciar etc.) nunca são ocultadas.

## Instalação

1. Feche o Revit.
2. Rode **`dist/ArkonSetup.exe`** e clique em **Instalar**.
3. Abra o Revit 2027. O botão **Arkon** fica na aba **Suplementos (Add-Ins)**.

O instalador:
- vale só para o seu usuário do Windows e não pede administrador;
- roda em qualquer Windows 10 ou 11, sem instalar nada antes;
- detecta uma versão já instalada e oferece **Atualizar** ou **Reinstalar**;
- avisa se o Revit estiver aberto e pede para fechar;
- registra o Arkon em **Configurações > Aplicativos instalados**, de onde dá para desinstalar.

Para desinstalar: em **Aplicativos instalados**, procure "Arkon para Revit 2027", ou rode o instalador de novo e clique em **Desinstalar**. Suas configurações e perfis ficam guardados em `%APPDATA%\Arkon`.

Instalação sem janela (para TI ou scripts):

```
ArkonSetup.exe /silent               instala
ArkonSetup.exe /uninstall /silent    desinstala
```

Código de saída: 0 sucesso, 1 falha, 2 Revit aberto.

Arquivos instalados: `Arkon.dll` em `%APPDATA%\Autodesk\Revit\Addins\2027\Arkon\` e o manifesto `Arkon.addin` em `%APPDATA%\Autodesk\Revit\Addins\2027\`.

### Instalar a partir do código

Com o [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), rode `.\install.ps1` (ou `.\install.ps1 -Uninstall`).

## Uso

**Botão Arkon:** abre ou fecha o painel lateral (dockável).

No painel:

| Ação | O que faz |
|---|---|
| Caixa ao lado de uma aba de plugin | Mostra ou oculta a aba inteira. |
| Caixa ao lado de um painel | Mostra ou oculta só aquele painel. |
| Abas nativas com painéis de plugins (ex.: Suplementos) | Só os painéis de plugins podem ser ocultados; a aba fica. |
| Mostrar tudo / Ocultar tudo | Ação em massa sobre todos os plugins. |
| Atualizar | Lê a ribbon de novo, se um plugin criou uma aba depois. |
| Buscar | Filtra a lista por nome de aba ou painel. |
| Perfis | Salve a combinação atual com um nome (ex.: "MEP", "Documentação") e aplique depois com um clique. Salvar com um nome já existente atualiza o perfil. |
| Abrir log | Abre a pasta de log do Arkon. |

**Botão Mostrar tudo (na ribbon):** volta tudo a aparecer, mesmo com o painel fechado.

O que você ocultou é lembrado entre sessões do Revit e reaplicado ao abrir o Revit, ao abrir documentos e ao trocar de vista.

## Onde ficam os arquivos

| Arquivo | Local |
|---|---|
| Configuração e perfis | `%APPDATA%\Arkon\arkon-revit2027.json` |
| Log | `%APPDATA%\Arkon\logs\arkon.log` |

Se o arquivo de configuração estiver corrompido, o Arkon guarda uma cópia (`*.corrompido-<data>.json`) e começa com tudo visível.

## Limitações

- **Ocultar não descarrega o plugin.** O código continua carregado. Atalhos de teclado e botões na Barra de Acesso Rápido de um plugin oculto continuam funcionando, e eventos automáticos do plugin continuam rodando.
- **Abas inteiras** são ocultadas pela biblioteca de ribbon do Revit (AdWindows), que a Autodesk não documenta oficialmente. Painéis usam a API documentada (`RibbonPanel.Visible`). Se uma versão futura do Revit mudar a AdWindows, ocultar abas inteiras pode parar de funcionar; ocultar painéis continua funcionando.
- Uma aba de plugin com o mesmo nome de uma aba nativa (ex.: "Estrutura") é tratada como nativa: só os painéis dela podem ser ocultados.

## Estrutura

```
src/Arkon.Core/         Regras, estado, perfis, persistência e log (sem dependência do Revit; testável)
src/Arkon/              Add-in do Revit: ribbon, painel WPF, eventos (o núcleo é compilado dentro de Arkon.dll)
tests/Arkon.Core.Tests/ Testes do núcleo (xUnit)
installer/ArkonSetup/   Instalador (.NET Framework 4.8, Windows Forms); embute Arkon.dll e Arkon.addin
dist/ArkonSetup.exe     Instalador pronto
install.ps1             Compila e instala direto, para desenvolvimento
```

## Desenvolvimento

```
dotnet build Arkon.slnx -c Release
dotnet test tests/Arkon.Core.Tests
```

O build gera o instalador em `installer/ArkonSetup/bin/Release/ArkonSetup.exe`. Copie-o para `dist/` ao publicar uma versão. A versão fica em `Directory.Build.props`.

O projeto compila também fora do Windows (útil para CI), mas só roda dentro do Revit no Windows.
