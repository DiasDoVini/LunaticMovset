[English](README.md) | **Português (Brasil)**

# Lunatic Cultist Movset

Mod para [tModLoader](https://github.com/tModLoader/tModLoader) (Terraria) que permite ao jogador se transformar no Lunatic Cultist e lutar com um moveset inspirado nos ataques do chefe. O mod também traz formas elementais (magos e cultistas) com kits próprios de magias.

- Autor: DiasDoVini
- Versão: 0.1 (`build.txt`)
- Lado: cliente e servidor (`side = Both`)
- Idiomas: inglês (`en-US`, o padrão) e português do Brasil (`pt-BR`), conforme o idioma do jogo (veja [Idioma](#idioma))

## Funcionalidades

### Forma do Cultista Lunar

Equipando a Máscara do Cultista (ou deixando-a no inventário), a tecla F assume ou deixa a forma. Segundo o tooltip do item:

- Voo livre com direcionais, teleporte para o cursor (dois toques lateral), corrida em alta velocidade com Shift.
- Ataques: esfera de energia (com carga), raio fantasmal, orbe verde que ergue um pilar de luz.
- Variações com Ctrl (esfera corrompida, clones, dragão), Shift (chuva de energia, planeta selecionado, selo estelar) e Alt (barreira, renovação, fúria).
- Tecla G: roda do Controle do Tempo (hora, clima, eventos e invocação de chefes vanilla).
- Tecla R: Supernova, a ultimate do cultista (recarga de 60 s após a explosão), com variações como estrela.

### Formas elementais

- Máscaras de formas elementais: Água, Fogo, Terra, Ar, Raio, Vazio, Luz, Trevas, Sangue e Gelo, além das formas Solar, Nebulosa, Poeira Estelar, Vórtice e Nulo (`Content/Elements`).
- Cada elemento possui um kit de magias (`Content/Elements/Kits`) com projéteis procedurais próprios.
- Tomos de magia (`SpellTome`) e glifos; a forma Nula usa um grimório (interface no inventário) onde um tomo pode ser colocado em cada tecla.
- Item `OmniMaguus` que reúne ciclos de formas (F assume a forma, Q alterna).
- Efeito de parar o tempo (`TimeStop`).

### Itens utilitários

- Selo do Santuário: ergue um santuário com um baú por forma, contendo a máscara e os tomos correspondentes.
- Tintura Cósmica (visual de céu noturno), Caixa do Culto Lunar e Caixa de Tomos (itens de teste), Ampulheta Estelar (item de teste que remove as recargas das ultimates).

### Efeitos visuais

Shaders compilados (`Assets/Effects/*.fxc`: `CosmicRobe`, `GravitationalLens`, `SpellDistortion`) e geração procedural de texturas e efeitos (`Common/`). Os sprites das magias e os céus dos pilares são lidos dos arquivos do próprio jogo em tempo de execução (`Terraria/Images/...`); nenhuma textura do Terraria é distribuída com o mod.

## Stack

- C# / .NET 8 (`net8.0`)
- tModLoader (API do Terraria e XNA/FNA)
- Localização em arquivos `.hjson`

## Estrutura de pastas

```
LunaticMovset.cs        Classe do mod (pacotes de rede: controle do tempo e invocação de chefes)
LunaticMovset.csproj    Projeto .NET (importa tMLMod.targets do tModLoader)
build.txt               Metadados do mod
description.txt         Descrição exibida no tModLoader (em inglês; português em description.pt-BR.txt)
Common/                 Sistemas compartilhados: controle do tempo, santuário, invocação de chefes,
                        buracos negros/lentes, texturas e efeitos procedurais, paleta cósmica
Content/
  Buffs/                Buffs da forma lunática
  Items/                Máscara do Cultista, selo, tintura, caixas, ampulheta
  Players/              Camadas de desenho e ModPlayer da forma lunática
  Projectiles/          Projéteis do moveset do Cultista
  Elements/             Formas elementais: kits, máscaras, projéteis, buffs, UI do grimório
Assets/Effects/         Shaders compilados (.fxc)
Localization/           Traduções en-US e pt-BR
BOSS-ART.md             Quais chefes vanilla cada forma usa como referência de arte
```

## Pré-requisitos

- tModLoader instalado (versão Steam) com as ferramentas de desenvolvimento de mods.
- SDK do .NET 8.
- O `LunaticMovset.csproj` importa `tMLMod.targets` de `<Program Files (x86)>\Steam\steamapps\common\tModLoader\`. Se o tModLoader estiver em outro lugar, passe `-p:TModLoaderPath="<pasta>"` (ou defina a variável de ambiente `TModLoaderPath`).

## Build e instalação

1. Clone o repositório dentro da pasta `ModSources` do tModLoader (ou aponte-a para ele).
2. No tModLoader, abra **Workshop > Develop Mods** e use **Build + Reload** em "Lunatic Cultist Movset".
3. Ative o mod em **Mods** e entre em um mundo.

## Idioma

O inglês (`en-US`) é o idioma padrão e o de reserva. O português (`pt-BR`) é usado automaticamente quando o idioma do jogo está em Português (Brasil). Para trocar, mude o idioma no menu principal do Terraria (**Configurações > Idioma**). Todos os textos, inclusive mensagens de chat e textos de combate, vêm de `Localization/*.hjson`.

## Uso

1. Obtenha a Máscara do Cultista (há uma receita provisória de teste: Espada de Madeira em Bancada) ou use a Caixa do Culto Lunar, que contém um de cada item.
2. Pressione F para assumir a forma e consulte o tooltip da máscara para a lista completa de controles.
3. Use o Selo do Santuário em um terreno vazio para obter as máscaras e tomos das demais formas. Atenção: ele arrasa o que estiver no local.

## Licença

O repositório não possui arquivo de licença.
