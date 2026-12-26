# Sylphie Framework

Framework de jogos em C# com ECS ([Roxy](https://github.com/baliestri/roxy-dots)), visão isométrica e mundo todo em 3D.
Os módulos ficam em `src/Sylphie.*`. Os protótipos ficam em `src/prototype` e servem para testar o framework em uso.

## Requisitos

- WSL com acesso aos executáveis do Windows e uma placa de vídeo compatível com Direct3D 12.
- SDK do .NET na versão de `global.json`.
- [`dxc`](https://github.com/microsoft/DirectXShaderCompiler/releases) no `PATH`, para compilar os shaders.

## Protótipo social

```bash
```

O script publica o servidor e o cliente para Windows em `artifacts/prototype-social` e abre um servidor e dois clientes.
O servidor fecha junto com o último cliente.

| Controle | Ação |
| --- | --- |
| Clique esquerdo | Anda até o tile ou senta no assento |
| `Q` / `E` | Gira a câmera 90° |
| Roda do mouse | Aproxima ou afasta |
| `1` a `4` | Acena, dança, ri ou aplaude |
| `Enter` | Abre e envia o chat |
| `B` | Abre ou fecha o modo de mobiliar |
| `Esc` | Cancela o chat, solta a peça, sai do modo de mobiliar ou fecha |

No modo de mobiliar, o clique escolhe uma peça da lista, pega uma da sala ou coloca a que está na mão. `R` gira e
`Delete` remove. A peça fica verde onde cabe e vermelha onde não cabe.

As opções abaixo são do cliente. Quando vão depois do nome do script, valem para os dois:

| Opção | Efeito |
| --- | --- |
| `--size 1920x1080` | Tamanho da janela ou da captura; o padrão é 1600x900 |
| `--turns 1` | Quantidade inicial de giros de 90° |
| `--connect 192.168.0.10:7777` | Endereço do servidor; o padrão é `127.0.0.1:7777` |
| `--name Ana` | Nome do avatar, com até 20 caracteres |
| `--skin`, `--hair`, `--shirt`, `--pants` | Cores do avatar, em `RRGGBB` |
| `--capture arquivo.png` | Salva um quadro de uma sala de exemplo, sem servidor, e encerra; use um caminho do Windows |
| `--time 700` | Simula os milissegundos informados antes da captura |
| `--benchmark 15` | Mede o tempo entre quadros, sem VSync, por 15 segundos e encerra |

### Servidor

| Opção | Efeito |
| --- | --- |
| `--bind 0.0.0.0` | Aceita conexões da rede local; sem ela, só deste computador |
| `--port 7777` | Porta TCP |
| `--bots 7` | Avatares que andam sozinhos, até 8 |
| `--room sala.json` | Arquivo da sala; o padrão é `room.json` ao lado do executável |

Só os móveis são salvos, até 2 segundos depois de cada mudança e ao encerrar com Ctrl+C. Sem o arquivo, a sala começa
com os móveis iniciais; para voltar a eles, apague-o. Um arquivo inválido impede a abertura e não é alterado.

Não há criptografia nem senha: não exponha o servidor à internet. Para jogar em rede local, o Windows pode pedir para
liberar o servidor no firewall.

```bash
```

## Modelos

`build_room.py` recria a sala; `build_furniture.py`, os móveis; `build_avatar.py`, o avatar e o marcador de destino. Os
três usam o Blender 5.3 do Windows. Troque o nome do script conforme o modelo:

```bash
"/mnt/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" --background --python-exit-code 1 \
  --python "$models\\build_room.py" -- "$models"
```

## Fonte

A interface usa a [Varela Round](https://github.com/google/fonts/tree/main/ofl/varelaround), com licença OFL 1.1.

## Verificação

```bash
dotnet tool restore
dotnet jb cleanupcode --profile="Built-in: Full Cleanup" Sylphie.slnx
dotnet jb inspectcode Sylphie.slnx --stdout --format=Text
dotnet build Sylphie.slnx
dotnet test --solution Sylphie.slnx
```
