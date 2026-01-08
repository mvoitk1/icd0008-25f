# HW05 – Execution Plan (Temporary)

Status: In progress

## Requirements
- Implement minimax with alpha–beta pruning
- Support game modes: h2h, h2ai, ai2ai

## Agreed Design
- AI logic lives in BLL
- New files: IAIPlayer, MinimaxAI, AIPlayer
- Minimal helpers in GameBrain (read-only)
- GameController decides whether current player is human or AI
- No UI changes
- No DAL changes

## Implementation Order
1. IAIPlayer interface
2. MinimaxAI (pure logic)
3. AIPlayer wrapper
4. GameController integration
5. Manual testing of all modes

## Explicit Non-Goals
- No difficulty levels
- No optimizations beyond alpha–beta
- No refactors outside AI path
