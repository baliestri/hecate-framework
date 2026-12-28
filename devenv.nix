{ config, lib, pkgs, ... }:

let
  solution = "Sylphie.slnx";
  scripts = "docs/brand src/prototype/Prototype.Animation/Assets src/prototype/Prototype.Audio/Assets src/prototype/Prototype.Interface/Assets src/prototype/Prototype.Scene/Assets tests/Sylphie.Tests/Assets/Music";

  commands = {
    build = "dotnet build ${solution}";
    test = "dotnet test --solution ${solution}";
    format = ''
      dotnet tool restore
      dotnet jb cleanupcode --profile="Built-in: Full Cleanup" ${solution}
      git ls-files -z '*.md' ':(exclude)CHANGELOG.md' | xargs -0 -r oxfmt --write
    '';
    inspect = ''
      dotnet tool restore
      dotnet jb inspectcode ${solution} --stdout --format=Text
    '';
    lint = ''
      shellcheck eng/*.sh
      shfmt --diff --indent 2 eng/*.sh
      ruff check --no-cache ${scripts}
      ruff format --no-cache --check --line-length 120 ${scripts}
      git ls-files -z '*.md' ':(exclude)CHANGELOG.md' | xargs -0 -r oxfmt --check
    '';
  };

  task = description: exec: {
    inherit description;
    exec = "set -euo pipefail\n${exec}";
    cwd = config.devenv.root;
    showOutput = true;
  };
in
{
  languages.dotnet = {
    enable = true;
    # The band that global.json asks for.
    package = pkgs.dotnetCorePackages.sdk_10_0;
  };

  packages = [
    pkgs.directx-shader-compiler
    pkgs.oxfmt
    pkgs.ruff
    pkgs.shellcheck
    pkgs.shfmt
  ];

  tasks = {
    "sylphie:build" = task "Build the solution" commands.build;
    "sylphie:test" = task "Run all tests" commands.test;
    "sylphie:format" = task "Clean up the code of the solution" commands.format;
    "sylphie:inspect" = task "Inspect the code of the solution" commands.inspect;
    "sylphie:lint" = task "Check the shell and Python scripts" commands.lint;
    "sylphie:validate" = task "Format, inspect, lint, build, and test, in this order" (
      lib.concatStringsSep "\n" [
        commands.format
        commands.inspect
        commands.lint
        commands.build
        commands.test
      ]
    );
    "prototype:animation" = task "Open the animation showcase on Windows, from WSL" "./eng/run-showcase.sh animation";
    "prototype:audio" = task "Open the audio showcase on Windows, from WSL" "./eng/run-showcase.sh audio";
    "prototype:input" = task "Open the input showcase on Windows, from WSL" "./eng/run-showcase.sh input";
    "prototype:interface" = task "Open the interface showcase on Windows, from WSL" "./eng/run-showcase.sh interface";
    "prototype:lighting" = task "Open the lighting showcase on Windows, from WSL" "./eng/run-showcase.sh lighting";
    "prototype:network" = task "Run the tour of the network showcase" "dotnet run --project src/prototype/Prototype.Network";
    "prototype:scene" = task "Open the scene showcase on Windows, from WSL" "./eng/run-showcase.sh scene";
  };
}
