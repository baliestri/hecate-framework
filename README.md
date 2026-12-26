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

O script publica o cliente para Windows em `artifacts/prototype-social/client` e o abre.

| Controle | Ação |
| --- | --- |
| `Q` / `E` | Gira a câmera 90° |
| Roda do mouse | Aproxima ou afasta |
| `Esc` | Fecha |

As opções abaixo vão depois do nome do script:

| Opção | Efeito |
| --- | --- |
| `--size 1920x1080` | Tamanho da janela ou da captura; o padrão é 1600x900 |
| `--turns 1` | Quantidade inicial de giros de 90° |
| `--capture arquivo.png` | Salva um quadro e encerra; use um caminho do Windows |
| `--benchmark 15` | Mede o tempo entre quadros, sem VSync, por 15 segundos e encerra |

## Modelo da sala

O script `build_room.py` recria `room.blend` e `room.glb` com o Blender 5.3 do Windows:

```bash
"/mnt/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" --background --python-exit-code 1 \
  --python "$room\\build_room.py" -- "$room"
```

## Verificação

```bash
dotnet tool restore
dotnet jb cleanupcode --profile="Built-in: Full Cleanup" Sylphie.slnx
dotnet jb inspectcode Sylphie.slnx --stdout --format=Text
dotnet build Sylphie.slnx
dotnet test --solution Sylphie.slnx
```
