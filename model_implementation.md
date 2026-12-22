# CulturalAstronomy — Integração do modelo dos Almendres no Unity

**Data:** 22 de dezembro de 2026  
**Estado:** primeiro protótipo integrado, com exploração em primeira pessoa e céu do Stellarium.

Este documento complementa o [README do projeto](README.md) e regista a implementação do primeiro cenário georreferenciado do CulturalAstronomy, desenvolvido no âmbito do TFM «Multimédia para astronomia cultural com Stellarium e Unity» (ISEL). O trabalho parte da integração astronómica previamente testada na cena `Exploration`, em macOS, sem utilização do Spout durante a execução.

![Protótipo dos Almendres com céu e iluminação astronómica](model_implementation_images/prototype_stellarium.jpg)

*Figura 1 — Fotograma da gravação do protótipo integrado de 22-12-2026. São visíveis o Sol, os monólitos, as sombras e referências de orientação ainda ativas durante o ensaio.*

## 1. Objetivo e estratégia

O objetivo desta etapa foi reutilizar o cenário desenvolvido em Blender para o Stellarium Scenery 3D e integrá-lo no Unity, preservando a geometria, as texturas, a escala e a relação espacial entre o terreno e o monumento. A cena `Exploration` mantém-se independente de um monumento específico, permitindo incorporar outros casos de estudo no futuro.

Foi adotada a importação de malhas FBX, em vez da reconstrução do relevo através do sistema Unity Terrain. O cenário utilizado corresponde ao terreno de detalhe de aproximadamente 1 × 1 km; a dimensão exata não foi medida nesta sessão. A versão anterior de 9 × 9 km tinha sido abandonada devido à insuficiência de detalhe na área do monumento.

```mermaid
flowchart TD
    A[Blender: terreno e modelo georreferenciado] --> B[FBX do cenário]
    A --> C[FBX dos markers]
    B --> D[Unity: geometria e materiais URP]
    C --> E[Validação da escala e orientação]
    E --> D
    D --> F[Exploration: colisões e navegação]
    G[Stellarium] -->|Skybox e unityData.txt| H[StreamingSkybox e StelLight]
    H --> F
```

## 2. Preparação do cenário no Blender

Foram selecionadas as versões finais da geometria e dos materiais, evitando a exportação de versões intermédias, pontos de controlo, câmaras e fontes de luz do Blender.

| Collection / objeto | Utilização |
|---|---|
| `Terrain_Integration/almendres_dtm_buffer` | Terreno recortado, com o modificador `Cromeleque Buffer Cut` |
| `Terrain_Integration/almendres_transition` | Malha de transição entre terreno e modelo fotogramétrico |
| `Cromeleque_Baked_Final` | 17 objetos do modelo final |
| `Orientation_Test` | Dez markers de orientação, exportados separadamente |
| `Cromeleque`, `Cromeleque_Baked`, `almendres_dtm` | Versões não incluídas na exportação final |
| `GCP_Terrain`, `GCP_Model`, `GCP_Vertical`, `Orientation_Test_NoCorrection` | Elementos auxiliares não incluídos na exportação principal |

![Organização do cenário no Blender](model_implementation_images/blender_outliner.png)

*Figura 2 — Collections e objetos disponíveis no ficheiro Blender.*

![Terreno de detalhe no Blender](model_implementation_images/blender_terrain.png)

*Figura 3 — Vista superior do terreno texturado.*

![Detalhe do modelo fotogramétrico](model_implementation_images/blender_detail.png)

*Figura 4 — Integração do monumento com o terreno envolvente. A diferença de tonalidade e resolução na transição permanece visível.*

### Verificação das texturas

A inspeção por Python dos nós `TEX_IMAGE` dos materiais das duas collections principais identificou 18 imagens. Todas estavam carregadas, existiam no sistema de ficheiros e não estavam empacotadas no Blender.

| Grupo | Quantidade | Resolução | Origem |
|---|---:|---|---|
| Modelo fotogramétrico | 17 | 4096 × 4096 px | `baked_textures_final/` |
| Terreno | 1 | 1040 × 792 px | `almendres_texture_detail.png` |

Os sufixos `.001` nos nomes internos das imagens do Blender não correspondem a alterações nos nomes dos PNG originais. As texturas de versões anteriores não foram necessárias.

## 3. Exportação e importação FBX

Foram exportados, sem erros reportados, dois ficheiros:

- `Almendres_Environment.fbx`: terreno, transição e monumento;
- `Almendres_Orientation.fbx`: markers de orientação da collection `Orientation_Test`.

Ambos foram colocados em `Assets/CulturalAstronomy/Environments/Almendres/Models/`. A separação permite utilizar os markers nos ensaios e ocultá-los na exploração normal.

### Configuração de exportação utilizada como referência

| Parâmetro Blender FBX | Valor |
|---|---|
| Selected Objects | Ativo |
| Object Types | Mesh |
| Scale | 1.0 |
| Apply Scalings | FBX Units Scale |
| Forward / Up | -Z Forward / Y Up |
| Apply Unit / Use Space Transform / Apply Transform | Ativos |
| Apply Modifiers | Ativo |
| Smoothing | Normals Only |
| Path Mode / Embed Textures | Copy / Ativo |
| Bake Animation | Desativado |

Esta configuração foi indicada para ambas as exportações; não foi disponibilizado um ficheiro de preset para auditoria independente. Não se alteraram deliberadamente os transforms internos dos objetos no Blender.

### Configuração do importador Unity

| Parâmetro | Valor observado inicialmente |
|---|---|
| Scale Factor | 1 |
| Convert Units | Ativo (1 m no FBX = 1 unidade Unity) |
| Bake Axis Conversion | Desativado |
| Import Cameras / Lights / Visibility / BlendShapes | Desativados |
| Mesh Compression | Off |
| Normals | Import |
| Tangents | Calculate Mikktspace |
| Generate Colliders | Inicialmente desativado; ativado posteriormente |

![Configuração do importador FBX](model_implementation_images/fbx_model_settings.png)

*Figura 5 — Configuração inicial do separador Model.*

## 4. Materiais e texturas URP

O importador identificou os 17 materiais do monumento e o material `rastMat` do terreno. Foram utilizados `Import via MaterialDescription` e `Use Embedded Materials`, seguidos das operações `Extract Textures` e `Extract Materials`.

As 18 texturas foram extraídas para `Textures/Extracted/` e os 18 materiais para `Materials/`. O remapeamento dos materiais do FBX foi concluído automaticamente.

![Remapeamento dos materiais FBX](model_implementation_images/fbx_material_remap.png)

*Figura 6 — Os 18 materiais externos associados ao FBX.*

Contudo, a inspeção dos materiais revelou que as texturas não estavam associadas à propriedade `Base Map`, apesar de os shaders URP/Lit terem sido criados corretamente. Uma associação manual confirmou a possibilidade de resolver o problema sem alterar o FBX ou os UV Maps.

### Ferramenta reutilizável: MaterialTextureMapper

Foi desenvolvido o script `Assets/CulturalAstronomy/Scripts/Editor/MaterialTextureMapper.cs`, acessível através de `CulturalAstronomy → Tools → Material Texture Mapper`.

A ferramenta permite selecionar pastas de materiais e texturas, procurar correspondências por nome normalizado, remover sufixos de duplicação e baking, sinalizar correspondências ambíguas, atribuir manualmente uma textura e aplicar opcionalmente propriedades de superfície mate. Não contém caminhos nem exceções específicos dos Almendres.

![Ferramenta de associação automática](model_implementation_images/texture_mapper.png)

*Figura 7 — Resultado de Find Matches: 17 correspondências automáticas e uma por resolver.*

| Resultado | Quantidade |
|---|---:|
| Materiais encontrados | 18 |
| Correspondências automáticas | 17 |
| Correspondências manuais | 1 |

O material `rastMat` foi associado manualmente a `almendres_texture_detail.png`. A aplicação das 18 associações foi confirmada sem problemas pelo utilizador. Não foi conservada nesta conversa a saída integral da consola após a aplicação.

A opção `Set matte surface properties` foi ativada, definindo a cor base a branco, `Metallic = 0`, `Smoothness = 0` e desativando a emissão. Estas propriedades são uma configuração inicial do protótipo, não uma calibração fotométrica dos materiais reais.

As pastas `Textures/Cromeleque` e `Textures/Terrain` contêm cópias adicionais dos PNG. A sua remoção deverá ser precedida de uma verificação das dependências dos assets. A ferramenta é genérica na associação de texturas, mas foi testada nesta sessão apenas com os materiais URP/Lit do cenário dos Almendres.

## 5. Integração na cena Exploration

O cenário foi introduzido como instância do FBX na cena existente, sem alterar os transforms internos das malhas. A estrutura relevante passou a ser:

```text
Exploration
├── FPSController
│   └── FirstPersonCharacter
├── Stellarium
│   └── LightImpostorSphere
├── TestEnvironment                  (desativado)
├── Environment
│   └── Almendres                     (Rotation Y = -90°)
│       └── Almendres_Environment
└── Validation
    └── Almendres_Orientation         (Rotation Y = -90°)
        ├── Grid_North_10m
        ├── Grid_North_20m
        └── True_*                    (8 markers)
```

A dificuldade inicial em localizar o modelo na janela Scene foi ultrapassada através do enquadramento do objeto. Os transforms dos objetos raiz foram normalizados antes de aplicar a rotação de correção dos eixos.

![Cenário importado no Unity](model_implementation_images/unity_terrain.png)

*Figura 8 — Geometria, relevo e texturas do cenário após importação.*

## 6. Validação da escala e da orientação

A origem BlenderGIS registada no trabalho anterior utiliza o sistema PT-TM06/ETRS89 (`EPSG:3763`): X = 6272 m, Y = -123315 m, latitude 38.5574668283° e longitude -8.0611515408°. A posição escolhida para construir os markers não coincide com esta origem global.

Os dez markers importados tinham `Transform.position = (0, 0, 0)`. As posições estavam incorporadas nos vértices das malhas. Por isso, foi criada uma segunda ferramenta reutilizável, `Assets/CulturalAstronomy/Scripts/Editor/GeometryInspector.cs`, disponível em `CulturalAstronomy → Tools → Inspect Selected Geometry`.

A ferramenta calcula `sharedMesh.bounds.center` e converte esse ponto para coordenadas globais com `TransformPoint`. O centro da caixa envolvente é uma aproximação à posição do marker; a interpretação pressupõe markers centrados e simétricos. A ferramenta não modifica os objetos.

![Marker de orientação selecionado](model_implementation_images/marker_grid_north.png)

*Figura 9 — Seleção de um marker para diagnosticar a orientação. O gizmo está associado à geometria selecionada.*

### 6.1. Conversão dos eixos

A comparação das diferenças horizontais entre os markers de 10 e 20 m confirmou uma distância de aproximadamente 10 m em cada direção e a seguinte convenção:

| Direção | BlenderGIS | FBX importado | Stellarium-Unity pretendido |
|---|---|---|---|
| Norte da grelha | +Y | -Z | +X |
| Este da grelha | +X | -X | -Z |
| Sul da grelha | -Y | +Z | -X |
| Oeste da grelha | -X | +X | +Z |
| Vertical | +Z | +Y | +Y |

Foi aplicada uma rotação de **-90° em Y** a `Environment/Almendres` e a `Validation/Almendres_Orientation`, mantendo posições a zero e escalas unitárias. A correção é uma transformação de referenciais, não uma correção da convergência meridiana.

Para coordenadas do FBX já importado, a transformação é:

```text
X' = -Z
Y' =  Y
Z' =  X
```

### 6.2. Resultados numéricos

As diferenças entre os centros dos markers de 20 m e 10 m, calculadas a partir dos registos da consola após a rotação, foram:

| Direção | ΔX (m) | ΔZ (m) | Azimute aproximado |
|---|---:|---:|---:|
| Grid North | 10.000000 | 0.000002 | 0.000° |
| True North | 10.000000 | 0.007829 | 359.955° |
| True East | 0.007829 | -9.999998 | 89.955° |
| True South | -10.000002 | -0.007829 | 179.955° |
| True West | -0.007828 | 9.999990 | 269.955° |

O azimute é definido por `atan2(-ΔZ, ΔX)`, convertido em graus e normalizado para [0°, 360°). As distâncias horizontais são aproximadamente 10 m nos cinco pares. Isto confirma a escala horizontal e a orientação dos markers, não uma validação independente de todas as dimensões do terreno.

O centro horizontal de referência dos markers após a rotação é aproximadamente `(4.611290, 3.340385)` nos eixos X e Z. Os azimutes absolutos inicialmente impressos pelo `GeometryInspector` usavam a origem global e, por isso, não deviam ser interpretados como azimutes relativos a este ponto. A utilização das diferenças entre pares elimina esse deslocamento.

### 6.3. Convergência meridiana

O desvio do norte geográfico relativamente ao norte da grelha, medido nos markers, é aproximadamente -0.04486°. Foi configurado `North Angle = -0.04486` no componente `StelController`. O código original aplica este parâmetro à rotação da skybox e ao azimute da iluminação.

![Configuração do North Angle](model_implementation_images/north_angle.png)

*Figura 10 — Configuração do controlador astronómico durante o ensaio.*

A aplicação do valor à representação astronómica ainda deve ser validada experimentalmente. A determinação do desvio a partir dos markers confirma a coerência da sua importação, mas não constitui uma nova determinação independente da convergência cartográfica. Não foi aplicada uma segunda rotação à geometria para corrigir a convergência.

## 7. Colisões e observador

Foi ativada a opção `Generate Colliders` no importador do FBX principal. A inspeção do `almendres_dtm_buffer` confirmou a presença de um `Mesh Collider` ativo, não convexo, sem `Is Trigger`, associado à mesma malha do `Mesh Filter`.

![Mesh Collider do terreno](model_implementation_images/mesh_collider.png)

*Figura 11 — Configuração de colisão do terreno.*

Os markers apresentavam coordenadas verticais entre cerca de 412 e 414 unidades. Por isso, a posição inicial do `FPSController` foi definida acima da zona central do monumento, em `(4.61129, 420, 3.340385)`, com rotação `(0, 90, 0)`. A gravidade permite ao controlador assentar sobre a superfície. A altura 420 é um ponto de arranque, não a altitude astronómica do observador.

![Primeiro teste em primeira pessoa](model_implementation_images/first_person_initial.png)

*Figura 12 — Primeiro ensaio de exploração, ainda com markers e antes dos ajustes finais da câmara.*

Foram ajustados os parâmetros do controlador original:

| Parâmetro | Inicial | Ajustado |
|---|---:|---:|
| Walk Speed | 5 | 1.4 |
| Run Speed | 10 | 3 |
| Use FOV Kick | Ativo | Desativado |
| Use Head Bob | Ativo | Desativado |
| FirstPersonCharacter: Position Y | 1.75 | 0.85 |
| Character Controller: Height | 1.8 | 1.8 |
| Character Controller: Center Y | 0 | 0 |

A altura nominal da câmara acima da base da cápsula passou de 2.65 m para 1.75 m (0.9 + 0.85). A altura real sobre o solo depende das colisões e da inclinação local. A navegação e as colisões foram testadas funcionalmente e confirmadas pelo utilizador, sem uma avaliação exaustiva de todas as superfícies. Não foi necessário alterar o código do `FirstPersonController`.

## 8. Integração com o céu do Stellarium

O cenário utiliza o mecanismo de integração astronómica já desenvolvido: Remote Control HTTP na porta 8090, execução do `skybox.ssc` através de F11, geração de seis imagens e `unityData.txt`, carregamento pelo `StreamingSkybox` e atualização da iluminação pelo `StelLight`.

A paisagem `Guereins` foi desativada para evitar a sobreposição de um horizonte fotográfico alheio ao cenário. A gravação final mostra o céu, a atmosfera, o disco solar e as sombras sobre o terreno integrado, sem a paisagem Guereins visível.

![Exploração do cenário integrado](model_implementation_images/prototype_exploration.jpg)

*Figura 13 — Fotograma do ensaio final de navegação com o céu do Stellarium.*

Durante a implementação foram usadas coordenadas aproximadas do monumento no `StelController` (latitude 38.55753°, longitude -8.061249°), com altitude provisória de 280 m. Foi também identificado um ponto no Google Maps (38.5575412947301°, -8.061217947106739°). Este último é diretamente compatível com os campos decimais do Stellarium, mas a sua aplicação efetiva não foi confirmada por um novo `unityData.txt` na sessão final. Nenhuma destas localizações deve ser confundida automaticamente com a posição geográfica efetiva da câmara.

## 9. Estado da implementação

| Funcionalidade | Estado em 22-12-2026 |
|---|---|
| Exportação e importação FBX | Concluída |
| Associação dos 18 materiais e texturas | Concluída |
| MaterialTextureMapper | Testado no cenário dos Almendres |
| GeometryInspector | Testado nos dez markers |
| Escala horizontal dos markers | Validada numericamente |
| Conversão de eixos e rotação do cenário | Validada nos markers |
| North Angle | Configurado; validação astronómica pendente |
| Navegação e colisões | Testadas funcionalmente |
| Altura nominal e velocidades do observador | Ajustadas |
| Skybox, iluminação e sombras no cenário real | Confirmadas visualmente |
| Ocultação dos markers para demonstração | Instrução final aceite; sem nova captura de confirmação |
| Precisão dos alinhamentos astronómicos | Por validar |

## 10. Limitações e trabalho futuro

- Determinar a posição geográfica e altitude efetivas do observador a partir do referencial e do datum vertical dos dados, substituindo a altitude provisória de 280 m. As coordenadas Y da malha não foram verificadas como altitude compatível com o Stellarium.
- Validar a aplicação do `North Angle` ao céu e à luz, comparando azimutes e alturas conhecidos com os markers e com o Scenery 3D.
- Implementar `ShadowValidation.cs` para comparar quantitativamente os vetores da luz direcional com os dados do Stellarium. Não se trata de medir diretamente os píxeis das sombras renderizadas.
- Rever o `LightImpostorSphere` a 250 m e o comportamento da ocultação do disco solar e lens flare perante o relevo.
- Avaliar a extensão limitada do terreno, a ausência de relevo distante e a diferença de textura na zona de transição. O horizonte local não representa necessariamente todo o horizonte astronómico real.
- Otimizar colisões, malhas e texturas se necessário; avaliar o desempenho e eliminar cópias de assets após verificar referências.
- Retomar a correção da precisão temporal do dia Juliano e da sincronização das atualizações de skyboxes identificadas na análise anterior.
- Evoluir as ferramentas de georreferenciação e de posicionamento do observador para permitir outros monumentos e ensaios reproduzíveis.

A validação realizada nesta sessão demonstra a integração funcional de um primeiro cenário e a coerência da conversão espacial dos markers. Não demonstra ainda a precisão astronómica absoluta da aplicação nem valida de forma independente o motor de cálculo do Stellarium.

## Referências internas e imagens

- [README — arquitetura e integração astronómica inicial](README.md)
- As figuras são capturas reais de 22-12-2026 e fotogramas extraídos da gravação final do utilizador. Não foram geradas imagens sintéticas de resultados experimentais.
- A atribuição e as condições de reutilização do modelo fotogramétrico e das ortofotografias devem ser verificadas antes de publicar os respetivos assets e imagens num repositório público.
