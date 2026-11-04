# RETOMADA ATUALIZADA — 04/11/2026

Este bloco substitui as premissas do checkpoint histórico de 29/10 abaixo. Auditoria somente leitura do jogo; nenhuma implementação, teste Unity, build ou ZIP foi executado nesta rodada.

## Estado encontrado

- Workspace principal em `main`, HEAD `c78e255e2e41eb8c9a221c3e7cf272bf037ec5d6`, igual ao `origin/main` local. Não retornar à branch antiga nem substituir o trabalho posterior. O manifesto `Docs/CampanhaOficial/BUILD_OFICIAL_MANIFEST.json` registra a versão oficial de 30/10, `1.0.0-oficial (0.6.0)`. A existência desse manifesto não comprova as pendências específicas deste chat.
- As únicas alterações locais encontradas no workspace principal pertencem ao relatório ABNT em `output/relatorio-resumido-abnt-2026-10-23/`: cinco arquivos modificados e um arquivo temporário do Word não rastreado. Todos foram preservados. Nenhum processo `Unity.exe` ou `playerwithtests.exe` estava ativo na inspeção.
- Os áudios do narrador JÁ chegaram e foram integrados por trabalho posterior: 15 WAVs em `Assets/Resources/Varginha/Narration/`, fonte/manifest em `ArtSources/Narration20261029/` e reprodução em `CampaignNarration.cs`, incluídos no commit `9e760c2`. Não usar mais a premissa de zero áudios. A auditoria atual não ouviu os takes nem executou testes de sincronização, pausa ou persistência; não declarar esses pontos aprovados por mera presença dos arquivos.
- Boss e hurtbox continuam pendentes: `CampaignManifestationCombat.cs:103` seleciona o atlas direcional atual, mas linhas 106–115 calculam a cápsula pelos atlases antigos CombatV2/FlowV1 com PPU34. Não houve diff nesses caminhos desde `e3dcdb8`. A referência aprovada permanece a mesma, sem nova geração de arte nesta rodada.
- QA final da cutscene continua sem aprovação posterior localizada. `final-cinema-verified.xml` registra 1 teste, 0 aprovados, 1 falha em 29/10. XMLs de 30/10 em `Docs/AlunosRedesign20261029/` registram 7/7 PlayMode e 19/19 EditMode para alunos, sem validar o teste cinematográfico pendente. Não confundir esses escopos.

## Saldo e agendamento confirmados

Consulta real em 04/11: janela de cinco horas com 4% usado (96% restante); janela semanal com 95% usado (5% restante), sem créditos disponíveis. Como a janela semanal já está abaixo do limite humano de 10%, não iniciar sprites, integração, testes ou outro lote pesado.

Reset semanal informado pela conta: **09/11/2026 às 10:44:37, Brasília** (`1794231877`). A MESMA automação `retomar-oizlede-toro-e-intera-es-da-casa` foi atualizada para **09/11 às 10:45:37**, um minuto depois. O reset de cinco horas em 04/11 às 12:11:33 não renova a janela semanal. Conferir novamente ambos os saldos na próxima execução; não inventar saldo nem usar créditos extras.

## Próximo lote autorizado

1. Inspecionar novamente o estado atual do workspace e eventuais entregas de outros chats; usar esse estado como baseline, preservando main oficial e arquivos locais. Este checkpoint está em branch documental isolada `codex/retomada-boss-2026-11-04`, baseada em c78e255, sem merge em main.
2. Com saldo suficiente, delegar sprites/animações da referência definitiva aprovada, sem novo redesign. Integrar em uma branch `codex/` isolada do main atual. Preservar o corpo alto e magro, olhos/fissuras vermelhos, lore de ser místico do submundo e identidade da imagem.
3. Corrigir a hurtbox a partir do sprite realmente exibido, preservando pés sólidos, IA, vulnerabilidade e alcance global. Testar socos reais frente/lados/diagonais, um dano por golpe e erro de longe.
4. Retestar somente a cutscene pendente e a regressão necessária, com um único runner isolado. Conferir capturas reais em 1280×720 e 1920×1080. Não reutilizar aprovação de variante ou teste diferente.
5. Verificar a integração atual da narração antes de propor mudanças ou marcar sincronização aprovada. Não reimportar os 15 arquivos nem substituir trabalho posterior por este pacote de recebimento antigo.
6. Atualizar evidências e fazer commit/push em branch `codex/`, sem force, merge ou alteração da versão oficial. **Não gerar build de distribuição, ZIP ou release**: última instrução humana deste chat é apenas commit/push; build manual pelo usuário.

## Histórico de 29/10 — não usar como estado atual

Última instrução humana: APENAS COMMIT/PUSH; usuário fará build manualmente. Ao conferir o encerramento, a build iniciada ANTES do cancelamento já havia concluído com sucesso. Ela não foi aberta, empacotada nem entregue. Preservada em Builds/Oizlede_0.5.4-beta_2026-10-29; resultado em windows-build.json. Não gerar outra build ou sobrescrever essa pasta: usuário fará a build manualmente. Não gerar build/ZIP na próxima rodada sem nova solicitação.

HEAD de implementação e2bf91b já enviado a origin/codex/campanha-15-fases-e-site. Casa em b8e55ad,3/3Player; Toro branca maior (218px), rodas8fases/bob/sombra e interior azul integrados. EditMode final33/33 e GPU de alpha/cabine1/1. Último E2E de cutscene ainda pendente: capturas inicialmente pegaram pausa/maçaneta; teste corrigido para porta e fases observadas de distância. Última tentativa não executou por DXGI_ERROR_DEVICE_REMOVED0x887a0005 durante buildPlayer. Não anunciar reteste final como aprovado. Nenhuma alteração de boss/hitbox entrou em runtime.

BOSS REFERÊNCIA DEFINITIVA: output/boss-prototipo-2026-10-29/referencia-aprovada/BossFinal_Aprovado_20261029.png, SHA256 f9de104b43868bf773e657c8c575541d10fc682f0604363f3f1904a89d0485a3. Imagem anexada pelo usuário substitui TODOS os protótipos anteriores. Corpo magro, cabeça/olhos/fissuras vermelhas desta imagem; criar sprites/animações após reset, preservar identidade, manter grande de ALTURA como antigo, sem musculatura exagerada. Nome do arquivo de origem não altera lore: ser místico do submundo, não extraterrestre nem identidade demoníaca. Aprovação explícita: utilize esse aqui, faça sprites quando reiniciar. Não gerar outro design.

HITBOX pendente: CampaignManifestationCombat.Pose usa sprite Directional20261026/ManifestationBoss mas calcula cápsula por CombatV2/FlowV1 antigos. Corpo atual~5.47x4.66world; hurtbox~1.71x2.51 e encolhe na recuperação. Corrigir núcleo da cápsula trigger com bounds/centro do sprite realmente selecionado, sem mudar escala, pés CircleCollider, IA ou alcance global. Testar golpes reais frente/lados/diagonais (ataque é cardinalizado),1dano por golpe e erro quando longe. Alteração ainda NÃO implementada.

NARRADOR preparado: Docs/CampanhaOficial/DUBLAGEM_NARRADOR_RECEBIMENTO_2026-10-29.md, output/recebimento-narrador-2026-10-29/manifest.json e entrada/README; Tools/Audio/check_narrator_delivery.py.9/9checks passaram;0áudios recebidos,15IDs aguardando. Sincronizar/integrar quando chegar, sem clips fictícios.

Saldo atingiu10% conforme limite novo humano; reset real confirmado16:57:25, retomar16:58:25. Usar MESMA automação retomar-oizlede-toro-e-intera-es-da-casa. Próximo limite10%, não15%. Preservar dirty pré-existente (URP/ProjectSettings/DocsQAAlpha/package_school/output antigos), saves, builds0.5.3 e fontes originais. GitHub push autorizado pelo usuário ao fechar esta rodada. Não force push ou reescreva histórico. Próximas ações: sprites boss da referência aprovada+hitbox real; fechar QA da cutscene; receber narrador; commit/push. Sem build automática.
