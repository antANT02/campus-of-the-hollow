# TASKS.md - Lista de Tarefas Atômicas

Este documento define a evolução incremental do projeto **Ashes of the Crown** (Godot 4.8 Mono / C#), baseada na estrutura atual (cenas em `scenes/` e scripts em `src/`). Cada item representa uma tarefa atômica e independente.

## Fase 1: Refinamento de Combate e Movimentação
- [x] 1. Ajustar transições e parâmetros da State Machine do player (`PlayerStateMachine`, `ConcreteStates`) para maior responsividade em esquivas e ataques.
- [x] 2. Conectar o sistema de `InputBuffer` às ações de ataque e rolagem no `PlayerController`.
- [x] 3. Integrar o `StatsComponent` do inimigo (`aluno_infectado.tscn` / `EnemyController`) para receber dano via sistema de `Hurtbox`/`Hitbox`.
- [x] 4. Implementar feedback de dano visual/sonoro básico (flash de material ou interrupção de animação) no `EnemyController`.

## Fase 2: Gestão de HUD e Interface
- [ ] 5. Conectar o `HudPresenter` aos sinais do `StatsComponent` do Player para atualização em tempo real de Vida e Stamina na cena `HUD.tscn`.
- [ ] 6. Adicionar suporte na HUD para exibição de itens equipados e quantidade de Biomassa coletada (`BiomassaDrop`).

## Fase 3: Mundo, Progressão e Save
- [ ] 7. Validar e expandir a interação com o marco do mundo (`FarolQuarentena.cs`) para checkpoint / descanso.
- [ ] 8. Implementar serialização básica no `SaveManager` utilizando `SaveDataDTO` para salvar posição, vida e flags de eventos (`EventFlagService`).
- [ ] 9. Conectar o carregamento automático ou manual do save ao iniciar a cena bootstrap (`main_bootstrap.tscn`).

## Fase 4: Otimização e Polimento
- [ ] 10. Configurar transições de áreas no `AreaStreamer` para carregamento dinâmico de sub-cenas do mundo.
- [ ] 11. Realizar varredura final de compilação (`dotnet build`) e testes de estabilidade nas cenas principais.
