# Hecate Framework Changelog

## [2027.1.0](https://github.com/baliestri/hecate-framework/compare/v2026.12.1..v2027.1.0) - 2027-01-02

### ⛰️  Features

- *(assets)* Read the colors of the vertices of a model - ([2f2af78](https://github.com/baliestri/hecate-framework/commit/2f2af782c1cab2c176f357b8c760053958c3acf5))
- *(brand)* Replace the head of the logo - ([8b78266](https://github.com/baliestri/hecate-framework/commit/8b78266ed52c279c6b7eb1399d59decf26b1c965))
- *(engine)* Choose the starting angle and height of the cameras - ([ae76632](https://github.com/baliestri/hecate-framework/commit/ae766324412cb95d990733cf1daaa3db0a9792a8))
- *(graphics)* Show light in the air in some places - ([9c86ff4](https://github.com/baliestri/hecate-framework/commit/9c86ff436897bb58a334645e863ad2a5df046893))
- *(graphics)* Cast shadows from what is not drawn - ([a3dd0fb](https://github.com/baliestri/hecate-framework/commit/a3dd0fb1d7b81f0373e0eac13a3a4cf890d122fa))
- *(graphics)* Make liquids run along their mesh - ([1d0526a](https://github.com/baliestri/hecate-framework/commit/1d0526accd1e9f041747b1378cd3003984cdce04))
- *(graphics)* Add foam, ripples, and shine to liquids - ([8636b25](https://github.com/baliestri/hecate-framework/commit/8636b25831d1925ba8977110dff3b929d2640b16))
- *(graphics)* Draw the surface of liquids - ([948875e](https://github.com/baliestri/hecate-framework/commit/948875ee83743d2bd48ccbdab36e07b89bb03901))
- *(interface)* Remake the HUD and show cuts - ([2ea7e7c](https://github.com/baliestri/hecate-framework/commit/2ea7e7cd65dfe0264750572dc2b6211af8532c7e))
- *(interface)* Show outlined text and images in a sentence - ([f9d0d9d](https://github.com/baliestri/hecate-framework/commit/f9d0d9dbb33167343d576ad932ff0cb05fe3deb5))
- *(interface)* Add a page with corners, gradients, and shadows - ([ec220b3](https://github.com/baliestri/hecate-framework/commit/ec220b3e67eb175d51191027927a573806fe2ee6))
- *(liquids)* Add a river with a waterfall - ([b2e2cad](https://github.com/baliestri/hecate-framework/commit/b2e2cad999af32137208decc1f6f0d54b231ad18))
- *(liquids)* Show materials, looks, and night - ([2ae157b](https://github.com/baliestri/hecate-framework/commit/2ae157b5a2d40b7dc162b8c1f543050ea0987db9))
- *(liquids)* Add a showcase of still liquids - ([82eb331](https://github.com/baliestri/hecate-framework/commit/82eb331dc1a00786a25c169db2ed3622b2c00440))
- *(packages)* Make the modules compatible with Native AOT - ([da6e0ed](https://github.com/baliestri/hecate-framework/commit/da6e0edde0e536d40f87aec4e9c1e8158bf80789))
- *(packages)* Make a NuGet package of each module - ([b9595da](https://github.com/baliestri/hecate-framework/commit/b9595da3ba81c6357ef77e4010b140a511dd16c7))
- *(site)* Publish the unreleased changes as next - ([977c121](https://github.com/baliestri/hecate-framework/commit/977c121757e6158644b95c5967e7ed12420668c5))
- *(ui)* Add rounded cuts, slants, radial progress, and gray - ([e74589e](https://github.com/baliestri/hecate-framework/commit/e74589e2d05638564c64a8b8f0ee46d3d59e365b))
- *(ui)* Add outlines, shadows, and images to text - ([aac0606](https://github.com/baliestri/hecate-framework/commit/aac060648b7847079fe772ef66f0e966ec235dd5))
- *(ui)* Add shadows, gradients, and a radius for each corner - ([b685e01](https://github.com/baliestri/hecate-framework/commit/b685e01a035b315284213674867d59e22e8dc6ff))
- *(watermill)* Show the beam only in front of the door - ([3d4fdae](https://github.com/baliestri/hecate-framework/commit/3d4fdaed4a64f2ee07f7777b38afddfaa58f41d7))
- *(watermill)* Move the camera without moving the light - ([4812fe9](https://github.com/baliestri/hecate-framework/commit/4812fe9132a7fcd8be419bc57bca23bc37b1f6e8))
- *(watermill)* Use the cameras of the engine - ([a7a8487](https://github.com/baliestri/hecate-framework/commit/a7a848700d3859a3572febfc6969dbdc2c9f7626))
- *(watermill)* Add a cinematic HD-2D showcase - ([c7e1db2](https://github.com/baliestri/hecate-framework/commit/c7e1db2669970d41b4f38d39b55e71e63ac756e9))

### 🐛 Bug Fixes

- *(ci)* Inspect only C# files before a release - ([76c579d](https://github.com/baliestri/hecate-framework/commit/76c579dd4f673f32e1f30692f1a3710165bf1935))
- *(packages)* Restore the analyzers only from NuGet - ([344d315](https://github.com/baliestri/hecate-framework/commit/344d315821849cc617593ee501e49d4f4be559c7))
- *(packages)* Ignore the version in the environment when packing - ([c12c18e](https://github.com/baliestri/hecate-framework/commit/c12c18eb4d51f0f2f9c74589f6a2d1a9b7ab215c))

### 🚜 Refactor

- *(input)* Read and write the bindings without reflection - ([9658798](https://github.com/baliestri/hecate-framework/commit/96587986dbf7fccd6c369d1fcdc95a42eab253e3))
- [**breaking**] Rename the framework from Sylphie to Hecate - ([7e941a5](https://github.com/baliestri/hecate-framework/commit/7e941a559d243cde8991afa70e0459e87b4c498a))

### 📚 Documentation

- *(wiki)* Show how to publish with Native AOT - ([6a17298](https://github.com/baliestri/hecate-framework/commit/6a17298ddf85e9818c2d9c09f367dd5be3a1922e))
- *(wiki)* Show the HD-2D and watermill showcases - ([e3429ac](https://github.com/baliestri/hecate-framework/commit/e3429acef617ed086234373c16854d953178baef))
- Show how to install the packages - ([2f9d63d](https://github.com/baliestri/hecate-framework/commit/2f9d63dcda1bd5ee33c91017dfa833445e2822ee))
- Describe the framework as modular and seen from above - ([76685f9](https://github.com/baliestri/hecate-framework/commit/76685f9ccf23c2696bf98aaf0b46d4af539a03ce))

### 🎨 Styling

- Put the closing parenthesis of primary constructors on its own line - ([e1e1cc9](https://github.com/baliestri/hecate-framework/commit/e1e1cc9424adb90a2b52f0581e181959c0bcfdd0))

### ⚙️ Miscellaneous Tasks

- *(release)* Publish the packages on NuGet - ([b0740dc](https://github.com/baliestri/hecate-framework/commit/b0740dc9f8e95345859f2dcaa9526bfb984cb1b5))
- *(release)* Back-merge v2026.12.1 into develop - ([0dc8b37](https://github.com/baliestri/hecate-framework/commit/0dc8b37ba96ccd14e3a93ee4a2a58d0af5e6378c))
- Publish and open the liquids showcase - ([784c116](https://github.com/baliestri/hecate-framework/commit/784c1161455e2fa2b56d49d5e9aa39f6719e2a64))
- Publish and open the watermill showcase - ([05ef563](https://github.com/baliestri/hecate-framework/commit/05ef563a6a44aa47653972fa2831ad6be65509c5))

## [2026.12.1](https://github.com/baliestri/hecate-framework/compare/v2026.12.0..v2026.12.1) - 2026-12-31

### ⛰️  Features

- *(animation)* Play the frames of an image - ([12fc2c0](https://github.com/baliestri/hecate-framework/commit/12fc2c0c7f40fde57b2d76c9d2d3d49ff6fa5206))
- *(assets)* Read the textures of models - ([fcd9683](https://github.com/baliestri/hecate-framework/commit/fcd9683e8ae7d11dd9ff63e38524d5438c7dd0aa))
- *(assets)* Load color tables from cube files - ([e2c4c5d](https://github.com/baliestri/hecate-framework/commit/e2c4c5dc687231c054d3d4d6e95de4dccd2da706))
- *(effects)* Show the effects with both cameras - ([9e46521](https://github.com/baliestri/hecate-framework/commit/9e4652181ac13023564d9c699b78682cf5d986ce))
- *(effects)* Prepare the effects when the showcase opens - ([e8f1c91](https://github.com/baliestri/hecate-framework/commit/e8f1c910fb8b3d910d5873e090695d9f7fc23004))
- *(effects)* Showcase depth of field blur shapes - ([70f17c6](https://github.com/baliestri/hecate-framework/commit/70f17c6a4da975f27aa37565ac61947d27f60f27))
- *(effects)* Show color tables - ([2c7c9fb](https://github.com/baliestri/hecate-framework/commit/2c7c9fb5912971e32b55140e19fd80e7932e1bf4))
- *(effects)* Show transparent things over a blurred ground - ([c06b83c](https://github.com/baliestri/hecate-framework/commit/c06b83cc29b7865a64df864ce77b872e3cf4eef3))
- *(effects)* Show light in the air in a scene - ([1f61b62](https://github.com/baliestri/hecate-framework/commit/1f61b62241f17767436f97b162733c24b0606006))
- *(effects)* Show the scene at other resolutions - ([6f48432](https://github.com/baliestri/hecate-framework/commit/6f484327e802c4067a6c36de78ef4ad6e115a1fe))
- *(effects)* Show depth of field and color grading - ([fe3f1a0](https://github.com/baliestri/hecate-framework/commit/fe3f1a08a3138e24e0a6ae5191f829a80bf3efbf))
- *(effects)* Show the effects of the image in a showcase - ([ea6ca94](https://github.com/baliestri/hecate-framework/commit/ea6ca948629e86301ec08f4577ed465626edc942))
- *(eng)* Measure the HD-2D village - ([a6129a0](https://github.com/baliestri/hecate-framework/commit/a6129a051314637e0e3bf4a734474e24be146422))
- *(eng)* Measure the showcases with one command - ([b043cae](https://github.com/baliestri/hecate-framework/commit/b043cae4c25a25f539e2ba87f2eedb3e91673c5c))
- *(engine)* Add a camera with perspective - ([c4ca82f](https://github.com/baliestri/hecate-framework/commit/c4ca82fe1cb4aae1923e4406a58f0a9705979bc2))
- *(graphics)* Draw textures on meshes - ([512bdea](https://github.com/baliestri/hecate-framework/commit/512bdeaf249abeb8254a3a4045764a192f1ec9a1))
- *(graphics)* Prepare effects before they are used - ([dd94b13](https://github.com/baliestri/hecate-framework/commit/dd94b1316dd0086269884d6e92bc60d7b55dfd48))
- *(graphics)* Support polygonal depth of field blur - ([701282a](https://github.com/baliestri/hecate-framework/commit/701282ac8ad3261f4ed711aca765f7e6bb3fb6d1))
- *(graphics)* Change the colors of the scene with a table - ([954bc5c](https://github.com/baliestri/hecate-framework/commit/954bc5c81fdacb228c51821b8f1737ff88a45892))
- *(graphics)* Blur what is transparent by its own distance - ([67f341e](https://github.com/baliestri/hecate-framework/commit/67f341ec8f9659547bacf146578f9fd4a58ac2b1))
- *(graphics)* Release unused optional textures - ([47131ac](https://github.com/baliestri/hecate-framework/commit/47131ac32c4310dc7eb3d6bf1573ac717469d6d7))
- *(graphics)* Show light in the air - ([371bb9e](https://github.com/baliestri/hecate-framework/commit/371bb9eff1f9fad5b0092599b87be82468aa1f27))
- *(graphics)* Draw the scene at a chosen resolution - ([3248a0f](https://github.com/baliestri/hecate-framework/commit/3248a0fa98f79f2b93595d462c68f460eace02a0))
- *(graphics)* Blur what is out of focus - ([010e974](https://github.com/baliestri/hecate-framework/commit/010e97472bdfa03a68ad8c682f6d070d50d567ef))
- *(graphics)* Grade the colors of the scene - ([b734e24](https://github.com/baliestri/hecate-framework/commit/b734e24e53b99d58d322bec7939243135410e280))
- *(graphics)* Cover what is far with fog - ([31c1e47](https://github.com/baliestri/hecate-framework/commit/31c1e47955aef0c49795a8d2bd530760fdad2066))
- *(graphics)* Configure ambient occlusion and bloom - ([7c169a2](https://github.com/baliestri/hecate-framework/commit/7c169a2f8ef3a74adcbf9f1defd30f0df0622b66))
- *(graphics)* Light images and cast their shadows - ([8b521a4](https://github.com/baliestri/hecate-framework/commit/8b521a4b4f5a34a1941bb9cb3290c4d8268dab9c))
- *(graphics)* Stand images in the scene - ([1f0dea1](https://github.com/baliestri/hecate-framework/commit/1f0dea1771e402abda42bd111eb7babb90d5a67d))
- *(hd2d)* Add the camera with perspective and a benchmark - ([64460b8](https://github.com/baliestri/hecate-framework/commit/64460b8dc8884baf9d018b5daa5740f1cf269f2c))
- *(hd2d)* Add the effects of the image and pages to the panel - ([5264e2e](https://github.com/baliestri/hecate-framework/commit/5264e2eec0c1adbddea3a542563c9f27e1f3c45e))
- *(hd2d)* Vary the puffs of the smoke - ([7f0153d](https://github.com/baliestri/hecate-framework/commit/7f0153db22ef61ffd765b118fac2f9e48a7d794e))
- *(hd2d)* Add the fire, the rain, the altar, and a panel - ([7cbda4f](https://github.com/baliestri/hecate-framework/commit/7cbda4fc6dbca74a6a01275a21794d79c9260571))
- *(hd2d)* Add a village where a character in pixel art walks - ([d7ae4a7](https://github.com/baliestri/hecate-framework/commit/d7ae4a7e6309ef6138ada514a23458132cdc0e05))
- *(images)* Show the images with both cameras - ([a4b6afb](https://github.com/baliestri/hecate-framework/commit/a4b6afb38d04553b2ad1fa63b63d825bc8821b31))
- *(images)* Show textured models - ([ca94b84](https://github.com/baliestri/hecate-framework/commit/ca94b849a6d9541c030273d6b22c5eb102ec3984))
- *(images)* Show them in a showcase - ([6ab94aa](https://github.com/baliestri/hecate-framework/commit/6ab94aaf1ccae98610a5269bd954981629b34e7d))
- *(scene)* Show the scene with both cameras - ([e18d0cb](https://github.com/baliestri/hecate-framework/commit/e18d0cbb228beb347a9792bc9d4ded49c1f81710))
- *(site)* Add the documentation site - ([d7697cd](https://github.com/baliestri/hecate-framework/commit/d7697cd6735dad6c5cb8f136a6476cef511604c1))

### 🐛 Bug Fixes

- *(ci)* Check the format of C# files only - ([39d6022](https://github.com/baliestri/hecate-framework/commit/39d60224a72ebc381a13213bec33752750942b28))
- *(devenv)* Check new files that were not added to git - ([d791251](https://github.com/baliestri/hecate-framework/commit/d7912517dd86c9fd37a04357f892d974148ba2b9))
- *(effects)* Keep the trees away from the walls - ([2fd2394](https://github.com/baliestri/hecate-framework/commit/2fd23948827e6ed7659bd1ff085420f195c63cb2))
- *(graphics)* Recover from a failure to create the scene textures - ([d77a608](https://github.com/baliestri/hecate-framework/commit/d77a6087eaca0456b08e9fef2aa8393e83f05506))
- *(images)* Lower the light of the campfire - ([9e6145a](https://github.com/baliestri/hecate-framework/commit/9e6145a1e20c1454a3edd37233c987f4d7cd0a71))

### 🚜 Refactor

- *(network)* Measure every limit with the same clock - ([4f338a9](https://github.com/baliestri/hecate-framework/commit/4f338a95833370f14101f9d7b40a7d0e024cdbaa))

### 📚 Documentation

- *(wiki)* List the effects of the image of the HD-2D showcase - ([07bd324](https://github.com/baliestri/hecate-framework/commit/07bd324fb9e0cf852736fb05fb73a01fce8b7d7e))
- *(wiki)* List the effects of the HD-2D showcase - ([cb7dc0f](https://github.com/baliestri/hecate-framework/commit/cb7dc0f0b92ab836f4aa26812bf2bdcd62efc5b4))
- *(wiki)* List the HD-2D showcase - ([dee574a](https://github.com/baliestri/hecate-framework/commit/dee574a76032e2d390a836bb7765d9a8880726bb))
- *(wiki)* Measure every time again on a free machine - ([e826b0f](https://github.com/baliestri/hecate-framework/commit/e826b0fd909ee2af898ae56ca960bd93c7eb14d0))
- *(wiki)* Describe effects and images with a perspective - ([a1ba53a](https://github.com/baliestri/hecate-framework/commit/a1ba53a8b7bed5d035d4013c46a4b99b710c64f2))
- *(wiki)* Correct the links to the models of the scene showcase - ([58ec769](https://github.com/baliestri/hecate-framework/commit/58ec769cf25d081dd5a2b3526cd1c8e5b38f17b4))
- *(wiki)* State the limits of lamps and of masks that vanish - ([293be60](https://github.com/baliestri/hecate-framework/commit/293be60266c23be50a5a69816e02f84a9337f241))
- Say that the HD-2D showcase joins several capabilities - ([989b574](https://github.com/baliestri/hecate-framework/commit/989b5742657a3a4ccdef754e8254c97f18f8dc11))

### ⚡ Performance

- *(graphics)* Reuse bloom textures for depth of field - ([5c044cb](https://github.com/baliestri/hecate-framework/commit/5c044cb50b14ca35a3b4724c24a86941f5d1de11))

### 🎨 Styling

- *(effects)* Order the fields as the cleanup does - ([95c70f1](https://github.com/baliestri/hecate-framework/commit/95c70f1db4c3b76d891c519d58727c8de19621c8))
- *(wiki)* Format effects prototype markdown - ([fb751fa](https://github.com/baliestri/hecate-framework/commit/fb751fa5974e5ad4accbb5379a7caaebc722070d))

### 🧪 Testing

- *(graphics)* Ignore a single allocation of the runtime - ([4b9b22a](https://github.com/baliestri/hecate-framework/commit/4b9b22a74818bc7f45a0ffb7b1f4b4d892958fdd))
- *(network)* Check the idle deadline with a manual clock - ([a58e5fe](https://github.com/baliestri/hecate-framework/commit/a58e5fe32f7c71e44540e6ab4fe2f7090972b5bd))
- Take the least of several rounds in the memory tests - ([7d4de93](https://github.com/baliestri/hecate-framework/commit/7d4de935b818a6af3f467cf8fffc464d18aae11b))
- Measure garbage with a helper of every module - ([0250392](https://github.com/baliestri/hecate-framework/commit/02503926aaa8bb7ed57345800053cfc1cc231c15))

### ⚙️ Miscellaneous Tasks

- *(hd2d)* Publish the HD-2D showcase - ([7bb379f](https://github.com/baliestri/hecate-framework/commit/7bb379f1a98a8bbba8dc4ad0162dd8d61032fbad))
- *(release)* Merge branch 'release/v2026.12.1' into main - ([aeda7e5](https://github.com/baliestri/hecate-framework/commit/aeda7e53e411f7507d100c9b30bd2054cb900976))
- *(release)* Back-merge v2026.12.0 into develop - ([9e0cef1](https://github.com/baliestri/hecate-framework/commit/9e0cef1bb466bc1995850fa7c5707109281c74b3))
- *(site)* Check and publish the site - ([121719a](https://github.com/baliestri/hecate-framework/commit/121719a42d8bc72dc14097101657aeb29bfe9fce))
- Inspect pull requests without solution-wide analysis - ([e47bb12](https://github.com/baliestri/hecate-framework/commit/e47bb12d1aa80e32e0856c9ab7fe88aca74425b6))
- Run only what the changed files need - ([7122a54](https://github.com/baliestri/hecate-framework/commit/7122a547adf04f64a5571a8710843bdad0fd844d))
- Inspect only the changed files in pull requests - ([7658be3](https://github.com/baliestri/hecate-framework/commit/7658be33bed8e44f824c32a52eb24b86d19a15b3))

## [2026.12.0] - 2026-12-29

### ⛰️  Features

- *(animation)* Fade between the clips of two puppets - ([b61cdbb](https://github.com/baliestri/hecate-framework/commit/b61cdbb385a990bd76f1bdc26407c56386a1ceac))
- *(animation)* Add the animation showcase - ([6af5d6b](https://github.com/baliestri/hecate-framework/commit/6af5d6bcd960d91a88c2c1dad8b13b22e1e65f0a))
- *(animation)* Add skeletons and animation blending - ([289a6b3](https://github.com/baliestri/hecate-framework/commit/289a6b3820b2923a6617c1cb9fd2141f756c3b48))
- *(assets)* Load a set of files in the background - ([6f24f38](https://github.com/baliestri/hecate-framework/commit/6f24f385252f67f39658dca1d7fa57346ceaec69))
- *(assets)* Read every kind of asset from memory - ([47b494e](https://github.com/baliestri/hecate-framework/commit/47b494ef8a389f5948cc796a7392533abe6f107e))
- *(assets)* Load music from OGG files - ([00165b0](https://github.com/baliestri/hecate-framework/commit/00165b0d9a89a63aa9f51134d6de4e556f2f71ce))
- *(assets)* Load sounds from WAV files - ([d4e27fa](https://github.com/baliestri/hecate-framework/commit/d4e27faecf3e24617efe7a8b1eb5665a0b9250da))
- *(audio)* Change the volumes with sliders - ([ea5088a](https://github.com/baliestri/hecate-framework/commit/ea5088acf4640346664dd0519d6d97fbe890af7d))
- *(audio)* Fade between two pieces of music in the showcase - ([65ce3ad](https://github.com/baliestri/hecate-framework/commit/65ce3ad1ee850e5d7601aa52cc49535e386da220))
- *(audio)* Play music and fade from one to the next - ([adc02fa](https://github.com/baliestri/hecate-framework/commit/adc02fa4c96064ca3715edf98c5cedcb4abde220))
- *(audio)* Move a sound around the listener in the showcase - ([81042bb](https://github.com/baliestri/hecate-framework/commit/81042bbdd76f63cd68ca1b989e09f2d35f640d54))
- *(audio)* Place sounds in the scene - ([5e2d571](https://github.com/baliestri/hecate-framework/commit/5e2d57198c7f977ce395fa93f851c329ad620eb4))
- *(audio)* Repeat sounds without a gap - ([4a5633f](https://github.com/baliestri/hecate-framework/commit/4a5633fa660fc091b342e116ea3d10ebffcd03b9))
- *(audio)* Add a showcase of sounds and volumes - ([7c63714](https://github.com/baliestri/hecate-framework/commit/7c63714b022d8d8083a09f007df8d4c7bf4e24a4))
- *(audio)* Mix sounds in groups with volumes of their own - ([73842ea](https://github.com/baliestri/hecate-framework/commit/73842ea40a65021bb330f7e565a02c7585c51e3b))
- *(authentication)* Run the showcase in a terminal, with a tour that checks it - ([1e71068](https://github.com/baliestri/hecate-framework/commit/1e710681964911ba758215d9f7471e96d1f8f640))
- *(authentication)* Let in only who knows the password of an account - ([152c140](https://github.com/baliestri/hecate-framework/commit/152c140b45a100537d905bddcaa6fdd7e9d2a77d))
- *(authentication)* Add the messages of the protocol - ([522d588](https://github.com/baliestri/hecate-framework/commit/522d58802cb34f959c44c988259f34e7f36da459))
- *(authentication)* Save the accounts in a file - ([ac6b473](https://github.com/baliestri/hecate-framework/commit/ac6b4731f84a9bafb230249aaf53774918f74784))
- *(authentication)* Keep accounts, attempts, and sessions - ([f2cec20](https://github.com/baliestri/hecate-framework/commit/f2cec2041d700c99a95d844a9f83a40967de8f26))
- *(core)* Add signals - ([954251a](https://github.com/baliestri/hecate-framework/commit/954251aaf99c16c663e55123961bdf80d6be49fb))
- *(engine)* Expose the right of the camera - ([aaf6c88](https://github.com/baliestri/hecate-framework/commit/aaf6c88a33feeb7b34d13430aacaa39d0650c793))
- *(graphics)* Draw rectangles that face the camera - ([5ae40ef](https://github.com/baliestri/hecate-framework/commit/5ae40ef66af10a7ee1444c09608e78e617150133))
- *(graphics)* Draw transparent instances - ([9c38ca1](https://github.com/baliestri/hecate-framework/commit/9c38ca115b4b5a811d052695f33f4b11b0c04535))
- *(graphics)* Send meshes to the GPU in parts - ([2ec5b96](https://github.com/baliestri/hecate-framework/commit/2ec5b9698ce40d37b812f4f5817e083b7d2bbba4))
- *(graphics)* Remove meshes - ([6d2d7a1](https://github.com/baliestri/hecate-framework/commit/6d2d7a1f57ca69bca0ab41ee152f3e6d74a8048b))
- *(graphics)* Light a scene with up to 256 point lights - ([011bf58](https://github.com/baliestri/hecate-framework/commit/011bf588933fb4e52dba646b384e5b280066a588))
- *(graphics)* Cast shadows wherever the camera looks - ([1167423](https://github.com/baliestri/hecate-framework/commit/11674237673d29630cebf27e965f25a80980a353))
- *(graphics)* Draw colored images over the scene - ([b7ac6fe](https://github.com/baliestri/hecate-framework/commit/b7ac6fe5a2ace509b0f5a8b2c2d6e903f31e1c05))
- *(graphics)* Draw the interface over the scene - ([5864f1e](https://github.com/baliestri/hecate-framework/commit/5864f1e5084a9a758c34cd4fd46707b02d37acf1))
- *(graphics)* Add ambient occlusion and bloom - ([e702ac7](https://github.com/baliestri/hecate-framework/commit/e702ac73816a8c55c57022f97a9d14de7a1e6f1d))
- *(graphics)* Add shadows and frame capture - ([7d30943](https://github.com/baliestri/hecate-framework/commit/7d30943259ac78d74ab8229eda6073a31c01f06d))
- *(input)* Show every symbol in one screen - ([ca668b2](https://github.com/baliestri/hecate-framework/commit/ca668b260c8d91cf9e69e7713b873cf7c2ea2902))
- *(input)* Show the bindings with symbols - ([358e04d](https://github.com/baliestri/hecate-framework/commit/358e04db8143755459ad78403b8b59f1cc615ec4))
- *(input)* Tell the family of a controller and what a binding is made of - ([7a18888](https://github.com/baliestri/hecate-framework/commit/7a188880ee1d44b100f6bbdb3f6e2266c5e5ff54))
- *(input)* Let the player change the bindings of the showcase - ([906d966](https://github.com/baliestri/hecate-framework/commit/906d96691adf92db4e048a72fb500efbaf748782))
- *(input)* Add the input showcase - ([a345aae](https://github.com/baliestri/hecate-framework/commit/a345aae628b014812718ab9c2cd94030fcf32d50))
- *(input)* Bind actions to the controller - ([29e4ae0](https://github.com/baliestri/hecate-framework/commit/29e4ae062bd475600e5380cbf8df51aa948defb7))
- *(input)* Let players change and keep their bindings - ([92c64d1](https://github.com/baliestri/hecate-framework/commit/92c64d1a1fa80b5a7c78d16026d4701e17bdfd2f))
- *(input)* Add actions, maps and combinations - ([c782f24](https://github.com/baliestri/hecate-framework/commit/c782f24891c86b7db7d3561917accc3d83e421d6))
- *(input)* Track releases, drags and every mouse button - ([d1929c0](https://github.com/baliestri/hecate-framework/commit/d1929c0303b243ae862cff12667c8732d8139236))
- *(input)* Support the whole keyboard - ([9677e54](https://github.com/baliestri/hecate-framework/commit/9677e540ebaba11be31ed5325ff1412294297aa0))
- *(interface)* Show values and a screen of options - ([585110d](https://github.com/baliestri/hecate-framework/commit/585110d5d26a47859bfe4a3583e487b841f71cfb))
- *(interface)* Show the state of a game over it in the showcase - ([09d5fce](https://github.com/baliestri/hecate-framework/commit/09d5fced42517a900f2c8c710a4e9157199842f9))
- *(interface)* Write notes and carry pieces in the showcase - ([92ca7b3](https://github.com/baliestri/hecate-framework/commit/92ca7b3e0c04755395d609a7db2a42e89ca7fbc8))
- *(interface)* Add the interface showcase - ([c8a8a21](https://github.com/baliestri/hecate-framework/commit/c8a8a21c108571a70b41696f5a8b1018cdaa0c85))
- *(lighting)* Show shapes that vanish - ([5847dbe](https://github.com/baliestri/hecate-framework/commit/5847dbe96928d0263783c50ef1224109fa848011))
- *(lighting)* Show 64 lamps over the wide ground - ([89d483b](https://github.com/baliestri/hecate-framework/commit/89d483bac9ef06449b96bcd09ef04d00f57e5f91))
- *(lighting)* Measure the time of the frames - ([0870817](https://github.com/baliestri/hecate-framework/commit/0870817845d3cde1e579afbb54f6b863118e6265))
- *(lighting)* Show shadows over a ground larger than the screen - ([e063d09](https://github.com/baliestri/hecate-framework/commit/e063d097699027ad81722905a2acd3dd1aff53ac))
- *(lighting)* Add the lighting showcase - ([f91a0d7](https://github.com/baliestri/hecate-framework/commit/f91a0d7624bab490f7071dd938ead2c81f52ca02))
- *(network)* Show the health of the connection in the showcase - ([d95aa31](https://github.com/baliestri/hecate-framework/commit/d95aa3147e3ccda3d2b135f7c71f17f4ca6cb1a7))
- *(network)* Measure the latency and keep quiet connections - ([996b4b4](https://github.com/baliestri/hecate-framework/commit/996b4b498488b88eceed4e347c3f54f48461c988))
- *(network)* Tell what a client is doing and why it cannot connect - ([32087ff](https://github.com/baliestri/hecate-framework/commit/32087fff97e643b7bf4f2b9ee8dcb0c78c9dab44))
- *(network)* Choose the server of the showcase by its address - ([e6c3d32](https://github.com/baliestri/hecate-framework/commit/e6c3d325be9b23163c49f948d85054ffd9a9f46d))
- *(network)* Exchange messages over WebSocket - ([ce13a3d](https://github.com/baliestri/hecate-framework/commit/ce13a3d369672c2161c9b40a4e695fb6550448dd))
- *(network)* Tell what the network does in a tour - ([d8eea3e](https://github.com/baliestri/hecate-framework/commit/d8eea3eb2ad66393ebf9aff3b5ee9eecfdcd7d77))
- *(network)* Add the network showcase - ([ad3b412](https://github.com/baliestri/hecate-framework/commit/ad3b412952289ec20d153e6aa6635b69cacca8ae))
- *(network)* Add connections and message frames - ([436f9bb](https://github.com/baliestri/hecate-framework/commit/436f9bbb2cd34f367490c1b509642e4c1bdfa9d6))
- *(particles)* Add a panel to the showcase - ([bcb3dbd](https://github.com/baliestri/hecate-framework/commit/bcb3dbd66f8c722afb090b496ef729a44b0a9bd4))
- *(particles)* Show the rain under an overcast sky - ([d9d9925](https://github.com/baliestri/hecate-framework/commit/d9d99252a1172c8e7f5fe5b1d2d687ec0c05ac79))
- *(particles)* Give shape to the fire, the smoke, and the altar - ([06af0d0](https://github.com/baliestri/hecate-framework/commit/06af0d03feded759629cce1ce0ae94a44850643b))
- *(particles)* Show them in a showcase - ([b725526](https://github.com/baliestri/hecate-framework/commit/b7255260bdfc38650f7986fe9fc9d7e11e3bebeb))
- *(particles)* Add emitters described by data - ([3444eb3](https://github.com/baliestri/hecate-framework/commit/3444eb317dac06a04f2636f2883984fa26823b23))
- *(platform)* Give short names to keys and paddles - ([c76d12b](https://github.com/baliestri/hecate-framework/commit/c76d12b9ee306e3c28c66c21c36422dc6a403771))
- *(platform)* Name the buttons by the family of the controller - ([3554170](https://github.com/baliestri/hecate-framework/commit/35541702bb20e2861574dc22cbf7b41de7c6820e))
- *(platform)* Send sound to the default device - ([5823d08](https://github.com/baliestri/hecate-framework/commit/5823d0818fde5cb93bed1229e2ac7261a85934c4))
- *(platform)* Read controllers and make them vibrate - ([0a631e7](https://github.com/baliestri/hecate-framework/commit/0a631e7828d946d4dc4a214c5726295521e6f9f7))
- *(prototypes)* Show the commands in scenes, backgrounds, and sizes - ([c4e83bd](https://github.com/baliestri/hecate-framework/commit/c4e83bdb44ee44024a99cfc984d71197b9f18fb8))
- *(scene)* Go from one scene to another while the window goes on - ([566b669](https://github.com/baliestri/hecate-framework/commit/566b669bdb0944353ceac18ae37ef58df6318cc6))
- *(scene)* Measure the time between frames - ([39217c8](https://github.com/baliestri/hecate-framework/commit/39217c833fc2a9632a277d15ef8ced45283637bb))
- *(scene)* Move the blocks around the pointer - ([0b8c827](https://github.com/baliestri/hecate-framework/commit/0b8c8273c6e801f8cdae42c2b9fb3a4338934334))
- *(scene)* Add the scene showcase - ([58ed116](https://github.com/baliestri/hecate-framework/commit/58ed116baf9c9894670e4965d68d071c9983042e))
- *(ui)* Draw the commands with lines and a shape for each button - ([5c54379](https://github.com/baliestri/hecate-framework/commit/5c54379a0cf47e3320b0cbd6fb20f3433d924f9b))
- *(ui)* Compose the help of the virtual keyboard - ([32be963](https://github.com/baliestri/hecate-framework/commit/32be963fdbe3c1843b66fcbbb9fba46909542e12))
- *(ui)* Show the commands of the player with symbols - ([78e863f](https://github.com/baliestri/hecate-framework/commit/78e863fe12dfe0d1c2190e79dae198dd8c30395b))
- *(ui)* Add sliders, steppers, toggles, and progress bars - ([9109c6a](https://github.com/baliestri/hecate-framework/commit/9109c6a44e53830bcec768710decd1ad11c81022))
- *(ui)* Let controls change state without signals - ([a6f2f4b](https://github.com/baliestri/hecate-framework/commit/a6f2f4ba35d9b253df1db1ba50a9eb3a0cd4d0f1))
- *(ui)* Run actions of the game on an element - ([e0a18c8](https://github.com/baliestri/hecate-framework/commit/e0a18c815551883879803815d924b297b9ff631a))
- *(ui)* Drag with a controller - ([b7934a0](https://github.com/baliestri/hecate-framework/commit/b7934a04c2d19b7a51d99d7e2dcff22df635ac0a))
- *(ui)* Drag values from an element to another - ([58ee9c9](https://github.com/baliestri/hecate-framework/commit/58ee9c9f30987bcd9482f6c1bb4ae30e71213671))
- *(ui)* Explain elements with tooltips - ([fca245d](https://github.com/baliestri/hecate-framework/commit/fca245d2d328f225266c2fd156dce4b430311806))
- *(ui)* Draw an outline around elements - ([3793e30](https://github.com/baliestri/hecate-framework/commit/3793e3055eca7acc97f7682877cf7d92d79776c3))
- *(ui)* Slide what changes its place - ([96bc115](https://github.com/baliestri/hecate-framework/commit/96bc11590f6ac79991714b4bcf71514d6be204df))
- *(ui)* Show the characters of a text one after another - ([07039d5](https://github.com/baliestri/hecate-framework/commit/07039d51fcdcfe0c4b54ec7a543ab2fd4dd21ab2))
- *(ui)* Slide the content of a scroll - ([07d5d4d](https://github.com/baliestri/hecate-framework/commit/07d5d4d2a34802042668d5556e341b9f41553f20))
- *(ui)* Change the look of controls little by little - ([825e9b3](https://github.com/baliestri/hecate-framework/commit/825e9b3bcfc456522bcd581a9bf8fd9adfb6bae0))
- *(ui)* Move what enters and leaves - ([7439cbf](https://github.com/baliestri/hecate-framework/commit/7439cbf863ae0c75fd1f059ab93d8db12ee9163c))
- *(ui)* Transform what the canvas draws - ([8427021](https://github.com/baliestri/hecate-framework/commit/8427021ff67ecd15d477f3d16d26966700ecafb1))
- *(ui)* Write with a controller - ([89ed611](https://github.com/baliestri/hecate-framework/commit/89ed611fef545ba6ce522f07c7824fbf98acb110))
- *(ui)* Edit text on screens - ([c9e214b](https://github.com/baliestri/hecate-framework/commit/c9e214bb0059de3df474f3426eecb6068cc164ab))
- *(ui)* Scroll what does not fit - ([0f2f061](https://github.com/baliestri/hecate-framework/commit/0f2f061e75e8e94c83ba65593db88d6c1eca9a20))
- *(ui)* Move the focus with the keyboard and the controller - ([6de1f36](https://github.com/baliestri/hecate-framework/commit/6de1f366f4efc2f6e4b60a53a0835798b26b4fa7))
- *(ui)* Press buttons on stacked screens - ([e994778](https://github.com/baliestri/hecate-framework/commit/e9947788fe6746e091c8b24e6ef80701046cb2f2))
- *(ui)* Add and remove elements with the state - ([7349933](https://github.com/baliestri/hecate-framework/commit/734993357b77b518be9661f5d24f5da8fbe719a4))
- *(ui)* Compose screens from functions - ([7331455](https://github.com/baliestri/hecate-framework/commit/7331455296d41f5c43a9a22f6f29574fd3cf7471))
- *(ui)* Gather fonts and images in an atlas - ([cc3fcd5](https://github.com/baliestri/hecate-framework/commit/cc3fcd561930b6fd6238f0173168d0570324a69b))
- *(ui)* Add a button bar - ([9affe21](https://github.com/baliestri/hecate-framework/commit/9affe21bc92cf48d1e1f1603c19a5981a70c806f))
- *(ui)* Add fonts, text and a text field - ([97f61ff](https://github.com/baliestri/hecate-framework/commit/97f61ff1da15ff1ff72fefdfaec306307e8bb051))
- Add avatar model and animation loading - ([5a7888a](https://github.com/baliestri/hecate-framework/commit/5a7888a4a6c5eb16e1b947dd0b00882813d9446a))
- Add pointer clicks, camera rays and a fixed step clock - ([88080b4](https://github.com/baliestri/hecate-framework/commit/88080b427fa37b646569345d9fd3693798f40a56))
- Add orbit camera and render frame extraction - ([6fd6b73](https://github.com/baliestri/hecate-framework/commit/6fd6b73e10ba6928ee112606a82f6da118f4a413))
- Add solution base with core and input modules - ([4844624](https://github.com/baliestri/hecate-framework/commit/48446248c921da4a08bbdd842a91431bef11584d))

### 🐛 Bug Fixes

- *(assets)* Refuse damaged fonts instead of ending the program - ([886a8fb](https://github.com/baliestri/hecate-framework/commit/886a8fbf21d232c5670a0298d8533269cc865c5b))
- *(network)* Stop the server without an error while it accepts - ([e3642e2](https://github.com/baliestri/hecate-framework/commit/e3642e2e0502ca709178b31674a78d8de3282774))
- *(network)* Report TimedOut when the idle deadline passes during a read - ([32becf2](https://github.com/baliestri/hecate-framework/commit/32becf226b6b1df431013c21e2d213da1fa9f6cc))
- *(network)* Refuse to send messages larger than the limit - ([24d69b7](https://github.com/baliestri/hecate-framework/commit/24d69b7fd7afa0a8ed434efc4f0996c4322a5eb4))
- *(network)* Keep the port of the test server while it restarts - ([cc78336](https://github.com/baliestri/hecate-framework/commit/cc7833632bc8f1e567c6147ed76b9e874f0ec003))
- *(platform)* Keep pending accents out of the key names - ([55dcb65](https://github.com/baliestri/hecate-framework/commit/55dcb65aecc81631d6d2df168c53d77b17ec7e7e))
- *(ui)* Keep the joints of frames on whole pixels - ([333abe9](https://github.com/baliestri/hecate-framework/commit/333abe94141ba238f01eca1dbf60a510511a9b21))
- *(ui)* Create no garbage while the virtual keyboard is open - ([c371c41](https://github.com/baliestri/hecate-framework/commit/c371c41ee12cba42e9090c3bd52799140a6b6761))
- *(ui)* Create no garbage while a text field has the focus - ([280b686](https://github.com/baliestri/hecate-framework/commit/280b686749a9dc87302cd3059189b47ba36df6e9))

### 🚜 Refactor

- *(brand)* Keep the script of the blocks beside the logo - ([8bd4dea](https://github.com/baliestri/hecate-framework/commit/8bd4dea782e17f8e11342f81c94d2d67a3b27979))
- *(prototypes)* Share the font between the prototypes - ([c2814c5](https://github.com/baliestri/hecate-framework/commit/c2814c5d10a1e95f4482497e37dc981414dc2ee3))
- *(ui)* Remove the controls that screens replaced - ([29ba291](https://github.com/baliestri/hecate-framework/commit/29ba291569abf1f7f165f35d84492f635da19929))
- Leave the inspection of the solution without findings - ([34240b7](https://github.com/baliestri/hecate-framework/commit/34240b7f792950458d7ff91f82ffbdc4a0ed4d47))

### 📚 Documentation

- *(api)* Document every public member and require it in the build - ([fe3d928](https://github.com/baliestri/hecate-framework/commit/fe3d928532e3565772c20f1789f9206665374a47))
- *(brand)* Add the logo and the social preview - ([d376831](https://github.com/baliestri/hecate-framework/commit/d376831a52be80a0013225c9d86713717fc55bd7))
- *(contributing)* Describe the CI and the releases - ([f21f8e2](https://github.com/baliestri/hecate-framework/commit/f21f8e22343cf0041448d0c1dad563cc4d1d9266))
- *(contributing)* Add the contributing guide and the code owners - ([101b770](https://github.com/baliestri/hecate-framework/commit/101b770af52c1665c22731aebfd43d195efec7b2))
- *(readme)* Follow the structure of roxy-dots - ([2e33167](https://github.com/baliestri/hecate-framework/commit/2e331676bd3770c4f87122af245f2655100ce5fd))
- *(security)* Add the security policy - ([5568373](https://github.com/baliestri/hecate-framework/commit/5568373b99d41231b11719ecc5806d480388aca6))
- *(wiki)* Describe the authentication showcase - ([0088ca9](https://github.com/baliestri/hecate-framework/commit/0088ca9271fdfc1d29c8bd763a47359227e268e4))
- *(wiki)* Say who authenticates a connection - ([818a143](https://github.com/baliestri/hecate-framework/commit/818a1436f9f6b75afcc7c1b103b721fbd116a2d0))
- *(wiki)* Turn the coverage into an index of the showcases - ([f7a16c9](https://github.com/baliestri/hecate-framework/commit/f7a16c9319734e6de7e6f099a3c1dd422e0c246a))
- *(wiki)* List the network showcase - ([b4d1640](https://github.com/baliestri/hecate-framework/commit/b4d16406cc41f52008a7d6561a977fbbd0e6500d))
- *(wiki)* List the interface showcase - ([60f5011](https://github.com/baliestri/hecate-framework/commit/60f501148251c3bc1b1c6e664a6077a83532b47b))
- *(wiki)* List the input showcase - ([1f75b36](https://github.com/baliestri/hecate-framework/commit/1f75b36b9d9eed94e718e8dbe193bd231bb98c1b))
- *(wiki)* List the animation showcase - ([952bf7f](https://github.com/baliestri/hecate-framework/commit/952bf7fd3c116b4921f33d56fd244928524b8269))
- *(wiki)* List the showcases and what they cover - ([b01835d](https://github.com/baliestri/hecate-framework/commit/b01835dcebc0e8be2017640417a4212c827537f9))
- *(wiki)* Describe the controller modes - ([c3b571b](https://github.com/baliestri/hecate-framework/commit/c3b571bf27de206b63f5818876ec7387b228294d))
- Format the Markdown files with oxfmt - ([8e9b0b8](https://github.com/baliestri/hecate-framework/commit/8e9b0b80004983461d81c40da411a74dd842f019))

### 🎨 Styling

- Keep the brace style in shaders - ([b06b46f](https://github.com/baliestri/hecate-framework/commit/b06b46f2f57bb940db9946f98ee3077f2b4c178c))

### 🧪 Testing

- *(audio)* Ignore the bytes that garbage collections add - ([e23331e](https://github.com/baliestri/hecate-framework/commit/e23331e5971c5056cbe8640acb688f7a0df1527e))
- *(graphics)* Measure the memory of the draw list more than once - ([6574365](https://github.com/baliestri/hecate-framework/commit/65743652a98140a2f508f0d4f4c9ac2a5989a149))
- *(network)* Keep the threads of the pool free for the connections - ([6bfe273](https://github.com/baliestri/hecate-framework/commit/6bfe273332a67bcad1d8395c8afd7291c2c0a9e5))
- *(network)* Pass on Windows - ([3a92259](https://github.com/baliestri/hecate-framework/commit/3a92259094748cb00d35509f38b31d5b88631949))
- *(network)* Wait for the encryption to fail however long it takes - ([ac1f194](https://github.com/baliestri/hecate-framework/commit/ac1f194c0ffc5d8bfff0ee31a7eff8a37bbed77a))
- *(network)* Wait for the place of who is still asking - ([0d5d14a](https://github.com/baliestri/hecate-framework/commit/0d5d14aadafbb3a9142efc9a9f5a339417ca80e8))
- *(network)* Keep a quiet connection with a manual clock - ([48e7626](https://github.com/baliestri/hecate-framework/commit/48e76269c611382dde7423c9d869987a8e0eb6e7))
- *(prototypes)* Check what every showcase must follow - ([5794ed3](https://github.com/baliestri/hecate-framework/commit/5794ed36b2bc4fd29130cb7ef2f13399184a9029))

### ⚙️ Miscellaneous Tasks

- *(license)* Release under the zlib/libpng license - ([65ac683](https://github.com/baliestri/hecate-framework/commit/65ac683a7a3554ac61b26fdcc42d112d47535491))
- *(license)* Make the project proprietary - ([6bdecd0](https://github.com/baliestri/hecate-framework/commit/6bdecd0ceb71a61f1167b525020245f72652a8a7))
- *(release)* Merge branch 'release/v2026.12.0' into main - ([f2b8167](https://github.com/baliestri/hecate-framework/commit/f2b81673a91776e663c120100e8523739c82f3bd))
- *(release)* Publish CalVer pre-releases with their changelog - ([ed941c6](https://github.com/baliestri/hecate-framework/commit/ed941c6b713c1f699bb2017346a28efaf104ec46))
- Install the devenv of devenv.lock - ([54e7fcd](https://github.com/baliestri/hecate-framework/commit/54e7fcd2050b669d9412c110b86245d4ca2a0e91))
- Check pull requests on Linux and Windows - ([becba7e](https://github.com/baliestri/hecate-framework/commit/becba7e3bb27e1153e913dbe280f59c6df4912b6))
- Update README.md - ([5519887](https://github.com/baliestri/hecate-framework/commit/5519887bb0edce7efa795f501b5b6e91c4e23914))

### Build

- *(deps)* Bump Roxy.Entities version - ([0e052d6](https://github.com/baliestri/hecate-framework/commit/0e052d65efda494676a5af456fe0838e1423c0ef))
- *(devenv)* Run ReSharper only on the changed files - ([d2cfed8](https://github.com/baliestri/hecate-framework/commit/d2cfed818a22997db621dd9135a8e7fe400fea17))
- *(devenv)* Format and check the Markdown files - ([709257f](https://github.com/baliestri/hecate-framework/commit/709257f7f119c3f9a37e5aed487125439f24803a))
- *(devenv)* Add a development environment with tasks - ([e42cd99](https://github.com/baliestri/hecate-framework/commit/e42cd99e188716c124253a28798aa387bc500c3a))

## New Contributors ❤️

* @github-actions[bot] made their first contribution
* @baliestri made their first contribution in [#24](https://github.com/baliestri/hecate-framework/pull/24)
