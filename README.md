# CulturalAstronomy

Aplicação de exploração de património cultural e simulação astronómica com Unity e Stellarium, desenvolvida no âmbito do Trabalho Final de Mestrado (TFM) «Multimédia para astronomia cultural com Stellarium e Unity», no Instituto Superior de Engenharia de Lisboa (ISEL).

**Estado:** protótipo em desenvolvimento — integração astronómica funcional em macOS; integração do terreno georreferenciado ainda por realizar.

## Objetivos

- Explorar monumentos e paisagens culturais num ambiente tridimensional interativo.
- Representar o céu para diferentes localizações, datas e horas através do Stellarium, sem implementar um motor astronómico próprio.
- Relacionar a posição dos astros e a iluminação com a geometria e orientação dos monumentos.
- Permitir a inclusão de vários monumentos numa mesma cena e validar a coerência espacial e astronómica da representação.

O Cromeleque dos Almendres é o primeiro caso de estudo, não uma limitação da arquitetura da aplicação.

## Origem e organização do projeto

O projeto foi iniciado a partir de uma cópia independente do Stellarium-Unity, preservando a implementação de base e a cena `SkyboxTest`. A nova cena `Exploration` destina-se à exploração de diferentes locais e monumentos. Os componentes originais são mantidos sempre que possível, com alterações incrementais e verificáveis.

```text
Assets/
├── CulturalAstronomy/
│   ├── Astronomy/
│   ├── Environments/
│   │   └── Almendres/
│   │       ├── Materials/
│   │       ├── Models/
│   │       ├── Prefabs/
│   │       └── Textures/
│   ├── Georeferencing/
│   ├── Interaction/
│   ├── Scenes/
│   │   └── Exploration.unity
│   ├── Scripts/
│   ├── UI/
│   └── Validation/
│       └── Materials/
└── StreamingAssets/
    └── SkyBoxes/
        ├── 1/
        └── live/
```

![Estrutura inicial do projeto CulturalAstronomy no Unity](images_readme/project_structure.png)

As pastas funcionais reservam espaço para desenvolvimentos futuros; a sua existência não implica que todos os módulos estejam implementados.

## Arquitetura

```mermaid
flowchart TD
    K[StelKeyboardTriggers / F11] --> C[StelController]
    C -->|HTTP POST /api/scripts/run| S[Stellarium + Remote Control]
    S --> B[skybox.ssc]
    B --> F[6 PNG + unityData.txt]
    F -->|FileSystemWatcher| T[StreamingSkybox]
    T --> R[RenderSettings.skybox]
    T -->|Dados astronómicos via StelController| L[StelLight / Light]
    R --> V[Exploration]
    L --> V
    P[FPSController / FirstPersonCharacter] --> V
    E[Geometria do ambiente] --> V
```

A integração utiliza dois canais complementares: comunicação HTTP local para controlar o Stellarium e ficheiros para transferir a representação do céu e os dados de iluminação. O `skybox.ssc` suspende temporariamente a passagem do tempo durante a geração das faces, restaurando-a no final. O Unity carrega as imagens, aplica o material `Skybox/6 Sided` e atualiza a iluminação ambiental e direcional. Não existe transmissão contínua de vídeo neste modo; o céu é atualizado mediante nova geração da skybox.

| Componente | Responsabilidade |
|---|---|
| `StelController.cs` | Comunicação Remote Control, localização, tempo e propriedades do Stellarium. |
| `StreamingSkybox.cs` | Carregamento das seis faces, leitura dos dados e monitorização de `unityData.txt`. |
| `skybox.ssc` | Geração das imagens e exportação dos dados astronómicos pelo Stellarium. |
| `StelLight.cs` | Orientação e cor da luz direcional, iluminação ambiental, flares e disco solar auxiliar. |
| `StelMouseZoom.cs` | Alteração do campo de visão da câmara. |
| `StelKeyboardTriggers.cs` | Comandos de interação com o Stellarium. |
| `FirstPersonController.cs` | Navegação, gravidade, colisões e orientação da câmara, com Unity Standard Assets. |
| `StelGaze.cs` / `StelBackgroundMaterial.cs` | Funcionalidades associadas ao Spout, não utilizadas em `Exploration`. |

A cena utiliza componentes da Universal Render Pipeline (URP). O pós-processamento da câmara permanece desativado durante os ensaios iniciais, para reduzir interferências visuais.

## Configuração e execução (macOS)

### Pré-requisitos

- Unity Editor, na versão definida em `ProjectSettings/ProjectVersion.txt` do repositório, e dependências do projeto.
- Stellarium instalado em `/Applications/Stellarium.app`.
- Plugin Remote Control ativo no Stellarium, com servidor HTTP em `localhost:8090`.
- Script `skybox.ssc` disponível no Stellarium (na instalação analisada: `/Applications/Stellarium.app/Contents/Resources/scripts/skybox.ssc`).

### Arranque do Stellarium

O script `run_stellarium_skybox_live.sh`, colocado na raiz do projeto Unity, define `STEL_SKYBOX_DIR` para a pasta de escrita das skyboxes. A versão proposta utiliza a localização do próprio script para evitar caminhos absolutos dependentes do utilizador:

```bash
#!/bin/bash
set -e
PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
STELLARIUM_BIN="/Applications/Stellarium.app/Contents/MacOS/stellarium"
export STEL_SKYBOX_DIR="$PROJECT_DIR/Assets/StreamingAssets/SkyBoxes/live"
[[ -d "$PROJECT_DIR/ProjectSettings" ]] || { echo "Unity project not found"; exit 1; }
[[ -x "$STELLARIUM_BIN" ]] || { echo "Stellarium not found"; exit 1; }
mkdir -p "$STEL_SKYBOX_DIR"
exec "$STELLARIUM_BIN"
```

A partir da raiz do projeto, com qualquer instância anterior do Stellarium encerrada:

```bash
chmod +x run_stellarium_skybox_live.sh
./run_stellarium_skybox_live.sh
```

O Unity lê a pasta através de `Application.streamingAssetsPath`, e não diretamente através de `STEL_SKYBOX_DIR`. Os diretórios de leitura e escrita devem coincidir. Foi corrigido um caminho que ainda apontava para o projeto de origem.

A disponibilidade da API pode ser verificada com:

```bash
curl -s 'http://localhost:8090/api/main/status'
```

Na configuração macOS ensaiada, a geração dos PNG e de `unityData.txt` funcionou sem necessidade de alterar as permissões de scripting observadas. Caso ocorram erros de escrita, verificar a configuração do Stellarium e as permissões do diretório de saída.

### Execução no Unity

1. Abrir `Assets/CulturalAstronomy/Scenes/Exploration.unity`.
2. Confirmar que `Connect To Stellarium` está ativo, `Stel Port` é 8090, `Skybox Script Name` é `skybox.ssc` e `Default Skyname` é `live`.
3. Configurar a localização no `StelController` e manter `Allow Spout` e `Spout Mode` desativados.
4. Entrar em Play Mode e clicar na janela Game.
5. Pressionar F11 para gerar e carregar uma nova skybox.

| Comando | Função |
|---|---|
| W/A/S/D ou setas | Navegação (eixos Horizontal/Vertical do controlador) |
| Rato | Orientação da câmara |
| Roda do rato | Zoom por alteração do FOV |
| F8 / F9 | Recuar / avançar uma hora no Stellarium |
| F11 | Solicitar nova skybox |
| F12 | Alternância Spout, desativada em `Exploration` |

Após F8/F9, pressionar F11 para atualizar a representação visual do céu.

## Alterações à integração original

### Funcionamento sem Spout

Como o modo Spout não é utilizado no ambiente macOS, foi introduzida a opção `allowSpout` em `StelController.cs`. A inicialização e a configuração do modo de visualização passaram a tolerar a ausência de `StelBackground`. O comando F12 foi condicionado à opção `allowSpout` em `StelKeyboardTriggers.cs`.

Na cena `Exploration`, os objetos `Spout` e `StelBackground` e o componente `StelGaze` foram desativados. A câmara continua a utilizar a skybox. Os assets e packages originais não foram removidos: trata-se de independência de execução do Spout, não de eliminação completa das dependências de compilação. A compatibilidade com `SkyboxTest` foi confirmada nos testes reportados.

### Navegação

A ausência inicial de terreno fazia com que o observador caísse continuamente e a movimentação horizontal não fosse visualmente percetível, uma vez que a skybox não apresenta paralaxe translacional. A variação das coordenadas X/Z e a diminuição de Y confirmaram que o controlador e a gravidade estavam ativos. Foi criado um ambiente temporário com geometria e colliders para os ensaios seguintes.

Ainda não foram aplicadas as propostas de ajuste de velocidade, altura do observador, FOV Kick, Head Bob e clipping planes. Com a configuração inicial (cápsula de 1.8 m centrada em Y=0 e câmara em Y=1.75), a altura nominal da câmara acima da base da cápsula é 2.65 m; a altura efetiva sobre o solo terá de ser medida.

## Georreferenciação

O cenário dos Almendres foi previamente desenvolvido em QGIS e Blender e utilizado em ensaios com Stellarium Scenery 3D. A integração desse modelo no Unity ainda não foi realizada.

A convenção original do Stellarium-Unity, documentada em `StelGaze.cs` e coerente com a montagem das faces da skybox, é:

| Direção | BlenderGIS | Stellarium-Unity (`North Angle = 0`) |
|---|---|---|
| Norte | +Y | +X |
| Este | +X | −Z |
| Cima | +Z | +Y |

A correspondência pretendida é `(XUnity, YUnity, ZUnity) = (YBlender, ZBlender, -XBlender)`. Esta é uma relação entre referenciais, não uma instrução para aplicar cegamente uma transformação ao FBX: a conversão do exportador/importador precisa de ser verificada.

Pretende-se manter um referencial comum EPSG:3763 (PT-TM06/ETRS89), com origem local para evitar coordenadas Unity desnecessariamente grandes. A correção da convergência meridiana deverá ser aplicada de forma consistente, através de `northAngle` (rotação da skybox e correção da iluminação), sem duplicar a correção na geometria. O sinal e o valor efetivos ainda carecem de validação. A localização astronómica do observador deverá ser distinguida da origem geométrica da cena, sobretudo quando forem incluídos locais afastados.

## Validação experimental

### Geração e atualização da skybox

Em 21-12-2026 foi confirmada a escrita dos sete ficheiros no projeto CulturalAstronomy e a atualização visual no Unity. As datas de modificação registadas foram:

| Ficheiro | Hora de modificação |
|---|---|
| `Unity1-north.png` | 15:11:42 |
| `Unity2-east.png` | 15:11:44 |
| `Unity3-south.png` | 15:11:45 |
| `Unity4-west.png` | 15:11:47 |
| `Unity5-top.png` | 15:11:48 |
| `Unity6-bottom.png` | 15:11:49 |
| `unityData.txt` | 15:11:50 |

O intervalo entre a primeira imagem e o ficheiro de dados foi de 8 s, à resolução temporal do comando `stat`. Não corresponde à latência total do pedido F11. A ordem observada é compatível com a monitorização do ficheiro de dados para desencadear a atualização no Unity.

### Ambiente de teste

Foi criado um plano horizontal, quatro cubos coloridos para identificar os pontos cardeais e um pilar vertical de 5 m para testar a iluminação.

![Ambiente temporário de validação](images_readme/test_environment.png)

| Objeto | Posição (X, Y, Z) | Escala (X, Y, Z) | Cor |
|---|---|---|---|
| TestGround | (0, 0, 0) | (10, 1, 10) | Cinzento |
| North | (10, 1, 0) | (1, 2, 1) | Vermelho |
| East | (0, 1, −10) | (1, 2, 1) | Amarelo |
| South | (−10, 1, 0) | (1, 2, 1) | Verde |
| West | (0, 1, 10) | (1, 2, 1) | Azul |
| ShadowTest | (5, 2.5, −5) | (0.5, 5, 0.5) | Cinzento |

Valores de configuração definidos para o ensaio; não resultam de uma inspeção automática dos transforms. Os materiais dos cubos utilizam URP/Lit.

### Iluminação solar e sombras

Foram realizados três ensaios para 21-12-2026 (UTC), com latitude 38.55752945°, longitude −8.06124878°, altitude provisória de 280 m e `North Angle = 0°` como condição de referência. Uma troca inicial de latitude e longitude foi identificada através do `unityData.txt` e corrigida antes destes ensaios.

Para um pilar vertical de altura *h* e terreno horizontal, o comprimento teórico da sombra é `L = h / tan(α)`, sendo α a altura solar. O azimute da sombra é `As = (A + 180°) mod 360°`, sendo A o azimute solar. Com o referencial adotado, `ΔX = L cos(As)` e `ΔZ = −L sin(As)`.

| Hora UTC | Azimute solar (°) | Altura solar (°) | Azimute da sombra (°) | Comprimento teórico (m) | ΔX (m) | ΔZ (m) |
|---|---:|---:|---:|---:|---:|---:|
| 09:00 | 132.119 | 10.933 | 312.119 | 25.885 | 17.360 | 19.200 |
| 12:00 | 172.154 | 27.630 | 352.154 | 9.552 | 9.463 | 1.304 |
| 15:00 | 216.067 | 18.830 | 36.067 | 14.662 | 11.852 | −8.632 |

Os azimutes e alturas solares foram extraídos dos resultados `unityData.txt` fornecidos em cada ensaio. Os restantes valores foram calculados a partir desses dados.

| 09:00 UTC | 12:00 UTC | 15:00 UTC |
|---|---|---|
| ![Sombra às 09:00](images_readme/shadow_0900.png) | ![Sombra às 12:00](images_readme/shadow_1200.png) | ![Sombra às 15:00](images_readme/shadow_1500.png) |
| Noroeste | Norte, ligeiramente a oeste | Nordeste |

As capturas confirmam qualitativamente a alteração de direção e comprimento das sombras em função da hora. A sombra é mais longa de manhã e mais curta às 12:00, em coerência com os dados exportados. A orientação dos cubos permite verificar visualmente o referencial adotado.

A comparação preliminar por píxeis apresentou comprimentos aproximados de 25.7 m, 9.4 m e 14.5 m, respetivamente. Estes valores não são medições instrumentais: os enquadramentos diferem, os limites das sombras são difusos e existe sobreposição com o cubo Norte no ensaio das 09:00. Não se estabelece uma precisão angular ou métrica certificada a partir destas capturas.

O ensaio valida a coerência da transferência de dados do Stellarium para a iluminação Unity, não a precisão independente do motor astronómico do Stellarium.

### Estado dos testes

| Funcionalidade | Estado |
|---|---|
| Compilação e inicialização sem erros reportados | Validado |
| Remote Control e geração de skyboxes (F11) | Validado |
| Atualização de imagens e `unityData.txt` | Validado |
| Rotação da câmara, zoom, deslocação e gravidade | Validado |
| Desativação de F12 em Exploration | Validado |
| Alteração da hora (F8/F9) | Validado |
| Compatibilidade com SkyboxTest | Validado |
| Atualização da iluminação e sombras | Validado qualitativamente |
| Comprimento e orientação das sombras | Validação preliminar |
| Colisões com terreno e obstáculos | Por confirmar formalmente |
| Correspondência exata dos pontos cardeais na skybox | Por confirmar formalmente |
| Ocultação do disco solar e lens flare | Por validar |
| Convergência meridiana e terreno real | Por validar |

## Limitações identificadas e trabalho futuro

- **Validação quantitativa:** implementar `Assets/CulturalAstronomy/Validation/ShadowValidation.cs` para comparar o vetor da luz direcional com os valores solares exportados e projetar geometricamente a sombra, com exportação CSV. Esta medição não substitui a validação da sombra efetivamente renderizada.
- **Precisão temporal e cultura numérica:** rever o uso de `float.Parse()` para o dia Juliano e a precisão de `JSONObject`; utilizar cultura invariante na leitura e escrita numérica. Um `float` tem espaçamento de cerca de seis horas para os dias Julianos atuais.
- **Sincronização:** avaliar leituras concorrentes durante a escrita, pedidos HTTP assíncronos, dados temporais em cache e libertação de texturas/materiais. A localização exportada deverá ser verificada antes de aceitar uma nova skybox.
- **Iluminação:** rever o vetor do `Physics.Raycast` de `StelLight`, que utiliza uma convenção diferente da orientação documentada; validar ocultação e flares. Avaliar o `LightImpostorSphere` a 250 m e o respetivo material Standard, especialmente perante terreno com vários quilómetros de extensão e URP.
- **Navegação:** ajustar a altura de observação, velocidades e estabilização da câmara; validar colisões e limites de visualização.
- **Cenário georreferenciado:** importar geometria e texturas dos Almendres, adaptar materiais e colliders, validar escala, origem e norte verdadeiro. Desativar a paisagem Guereins do Stellarium para evitar um horizonte duplicado.
- **Expansão:** separar terreno, monumentos e metadados para permitir múltiplos locais na cena Exploration; comparar resultados com Stellarium Scenery 3D.
- **Reprodutibilidade:** registar versões efetivas do software, configurações e dados de ensaio. Definir política Git para as skyboxes geradas dinamicamente, distinguindo-as de assets estáticos; evitar commits involuntários de dados transitórios.

## Créditos e licenciamento

A integração astronómica baseia-se nos Stellarium-Unity Bridge Tools, desenvolvidos por Georg Zotti (LBI ArchPro), John Fillwalk (IDIA Lab) e colaboradores, incluindo Neil Zehr e David Rodriguez, conforme os cabeçalhos dos scripts originais. A navegação utiliza Unity Standard Assets. O Stellarium fornece a simulação astronómica e o script de geração das skyboxes.

Devem ser preservados os avisos de autoria e as licenças dos componentes originais. A licença global do novo repositório e os direitos de redistribuição dos modelos e texturas de terceiros deverão ser confirmados antes da publicação desses assets.

## Estado de referência

Documentação atualizada em 21 de dezembro de 2026, com base na análise dos scripts, configurações do Inspector e ensaios realizados no ambiente de desenvolvimento. As alterações propostas para etapas futuras não são apresentadas como funcionalidades já implementadas.

## Documentação do desenvolvimento

- [Implementação do modelo dos Almendres no Unity](model_implementation.md)