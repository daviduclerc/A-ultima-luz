# A Última Luz

Survival horror em primeira pessoa para PC (Windows), feito na Unity.

[![Baixar o jogo](https://img.shields.io/badge/Baixar_o_jogo-Windows-4A3AFF?style=for-the-badge)](https://github.com/daviduclerc/A-ultima-luz/releases/tag/v1.0)

Na página que abrir, baixe **A.Ultima.Luz.Jogo.zip**. Extraia tudo e abra **A Última Luz.exe**. Os arquivos "Source code" são o projeto da Unity, não o jogo pronto.

Se aparecer o aviso "O Windows protegeu o computador", clique em **Mais informações** e em **Executar assim mesmo**.

![Menu do jogo](docs/menu.jpg)

Yuri acorda amarrado no quarto de uma casa isolada. A energia cai, ele arrebenta a corda e encontra uma lanterna. Há mais alguma coisa na casa, e ele tem quatro dias para fugir.

A luz ajuda e atrapalha: a lanterna mostra o caminho, mas denuncia o jogador e esconde as pistas que só brilham no escuro.

**Projeto individual da residência de jogos, Trilha 3.**

## Como se joga

- **Objetivo:** ler as folhas espalhadas pela casa, descobrir os quatro números que só aparecem com a lanterna apagada, abrir o cofre do escritório, pegar a chave e sair pela porta do hall.
- **Vitória:** sair da casa.
- **Derrota:** ser pego quatro vezes. Cada captura custa um dia e devolve Yuri ao quarto.

| Tecla | Ação |
| --- | --- |
| W, A, S, D | Andar |
| Mouse | Olhar |
| Shift | Correr (gasta fôlego e faz barulho) |
| Botão direito do mouse | Ligar e apagar a lanterna |
| E | Interagir, ler, entrar e sair do armário |
| Espaço | Prender a respiração no armário; pular a cena de abertura |
| Esc | Pausar |

## Como abrir o projeto

1. Instale a **Unity 6000.6.0f1** pelo Unity Hub.
2. Clone este repositório, ou baixe em **Code > Download ZIP** e extraia.
3. No Unity Hub, use **Add > Add project from disk** e escolha a pasta. A primeira abertura demora, porque a Unity recria a pasta `Library`.
4. Abra a cena `Assets/AUltimaLuz/Casa.unity` e aperte Play.

O projeto usa a Universal Render Pipeline e o Input System. A Unity baixa os pacotes sozinha.

## Design de níveis

- **Introdução segura:** o quarto ensina a andar, usar a lanterna e se esconder. A entidade faz uma primeira visita que não pode matar o jogador.
- **Tensão e descanso:** quarto e banheiro ficam fora da ronda da entidade, que só começa quando o jogador lê uma folha fora do quarto ou abre o cofre. Três sustos marcam pontos-chave da fase.
- **Caminhos:** o corredor largo e as salas ligadas entre si formam voltas para despistar a entidade. Um atalho encurta a fuga final.
- **Legibilidade:** velas, as pistas das folhas e a vista de cada janela ajudam o jogador a se localizar.

![Mapa da fase](docs/mapa-da-fase.png)

O documento de design completo está em [`docs/GDD.docx`](docs/GDD.docx).

## Pastas

| Caminho | Conteúdo |
| --- | --- |
| `Assets/AUltimaLuz/Casa.unity` | A fase |
| `Assets/AUltimaLuz/Scripts` | Código C# |
| `Assets/AUltimaLuz/Pecas` | Móveis, portas e itens usados na fase |
| `Assets/AUltimaLuz/Versoes` | Versões anteriores da casa |
| `docs` | GDD e mapa da fase |

## Autoria e uso de inteligência artificial

Direção, escolhas de design e aprovação de cada etapa: Davi.

O projeto foi feito com apoio de inteligência artificial (Claude, da Anthropic). os modelos 3D, as texturas, as telas e a cena de abertura. 

O ponto de partida da ideia foi a série "How to Make a Basic First Person Horror Game in Unity", do YouTube.

## Material de terceiros

**Sons, todos CC0 (domínio público).** Parte deles foi cortada ou tratada para o jogo.

| Uso no jogo | Gravação | Autor |
| --- | --- | --- |
| Esforço na cena de abertura | [Man grunt, struggling](https://freesound.org/people/Yu_De/sounds/445009/) | Yu_De |
| Respiração calma | [Man Breathing](https://bigsoundbank.com/man-breathing-s2195.html) | Joseph Sardin |
| Respiração rápida | [Scared Male Heavy Breathing](https://freesound.org/people/casiba842/sounds/554307/) | casiba842 |
| Respiração da entidade | [Masked_Breathing_Raspy_Loop](https://freesound.org/people/Mediasaur/sounds/788055/) | Mediasaur |
| Grito da entidade | [Demonic Roar](https://freesound.org/people/Wenpire/sounds/515856/) | Wenpire |
| Batida da porta | [Wood Door Slam](https://freesound.org/people/MootMcnoodles/sounds/444409/) | MootMcnoodles |
| Lâmpada que estoura | [Fluorescent Lightbulb Break](https://freesound.org/people/sandb1ns/sounds/558969/) | sandb1ns |
| Chiado elétrico | [Electricity Sound](https://freesound.org/people/NachtmahrTV/sounds/556717/) | NachtmahrTV |
| Portas | [Old.Wooden.Door.Open.and.Close](https://freesound.org/s/814857/) | MorenaLuz |
| Portas | [Door Creak 02](https://freesound.org/s/390123/) | XPLOman |
| Portas | [Wooden-Door-opening+closing_mono](https://freesound.org/s/256214/) | hannagreen |
| Maçaneta e tranca | [Foley_Door_Wood_Handle_Metal_Locked_Sequence_Stereo](https://freesound.org/s/768656/) | Nox_Sound |
| Chave na porta | [Keys Unlocking door](https://freesound.org/s/406701/) | tlcolbe |

**Fontes, licença SIL Open Font 1.1:** Cinzel, EB Garamond e Caveat, com o texto da licença em `Assets/AUltimaLuz/Telas/LicencaDaFonte.txt`. O arquivo da IM Fell English, também OFL, está na pasta, mas não é usado.

**Personagem Yuri, na cena de abertura:** corpo feito a partir da malha base do [MakeHuman](https://github.com/makehumancommunity/makehuman) (CC0).
