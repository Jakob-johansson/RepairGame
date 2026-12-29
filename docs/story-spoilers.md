# Story spoilers

What happens in the story events, and where the pieces are. Don't read this before playing them.

## Chapter 2: The long table

1. **The tin.** Once the player has met Sune, something falls down in the storage room. Behind the shelf is Inga's cake tin,
   with Dad's drawing of "the long table" and a sealed envelope marked "Thursday".
2. **Inga** (in town) gets her tin back, and tells the player to ask around. Sune finds out that he was innocent all along.
3. **Asking around.** Nine people can say yes, and four of them are enough for the note. Everybody has to have introduced themselves first.
4. **The note** goes up on the notice board: for the same evening if the shop hasn't opened yet, otherwise for the next.
5. **The evening.** Everybody comes, asked or not (Viggo only once FixItFast is open). After closing, push the counter aside in the shop. Greet everybody, then talk to Inga. The phone rings: it's Dad.
6. **Afterwards.** +2 reputation and 60 kr per guest, coffee for tomorrow if Emelie is a friend, three batteries if Nilla is.
   A photograph on the shop wall has one head per guest. The envelope lies in the flat.

Going to bed instead only moves the evening to the next day.

## The phone in the bar

It rings on Tuesday evenings from day 9, until somebody answers. It's Birgit, Agneta's sister. Agneta has something to say about it afterwards.

## The forgotten box

1. **Finding it.** From day 8, once Inga has her phone back, there is an old box on the top shelf in the storage room. Never at the same time as the tin.
2. **Five phones** that nobody collected, each with a ticket in Dad's handwriting: Kevin, Lisa, Ralf, Emelie's mother, Mehmet's wife.
   One at a time, on the bench. Nobody pays, and the parts are on the house.
3. **Giving them back** in town: +2 reputation each, and friendship from the answers. The box and the bench say where the owner is.
4. **The empty box** has a note and a ticket without a name. +5 reputation.

## Sunday calls

Dad rings the flat every Sunday evening, until somebody answers. He brings up the first new thing on his list that has happened
(Inga, Sune, FixItFast, the box, the long table), and otherwise he talks about soup.

## The youth workshop

Yasmin, Elliot and Linnea, on Wednesday evenings once `YouthDoors` is bought. Six evenings in order (`youth_1` to `youth_6`), then small ones that repeat:
the toaster, Linnea's grandfather's phone, the one Elliot broke and owned up to, Yasmin's place at the technical school, and the lamp of eleven phones.

## Memories on old phones

Six of them (`PhoneMemories`), each belonging to one of the everyday customers: Sonja's bench, Tariq's song, Bengt's bread, Ellen's chess, Otto's boat, Maja's walk.

## The last evening of the year

Day 56 after closing. Everybody the player has met stands around a tree in the road, with one line each (`When: YearEnd`), Viggo only if there is peace.
The tree sums up the year in four or five pages (`YearEnd.Pages`), built from what the player has done. Whoever goes to bed instead gets the pages there.
Nothing about Dad's Thursday is said. When the secret is decided, this evening is a good place for it.

## Chapter 3: Radio Main Street

`RadioStory`. The radio in the bar and the one on the market play the same song with the same scratch, because there is a transmitter in Ralf's attic.
In 1994 he was nineteen and started a station. The first night he pressed the button and couldn't say a word for four minutes. Then he put on a tape,
went downstairs and opened a bar. The tape is still going.

1. From day 22, after `ralf_radio`: listen to the radio in the bar (`radio_same`), then talk to Ralf (`radio_ralf`).
2. Four of six neighbours have something for the station (`radio_nilla`, `_sune`, `_mehmet`, `_emelie`, `_kevin`, `_agneta`).
3. The jar on the notice board changes to a mast (45 000 kr). What was in the other jar stays there.
4. The evening after it's built: up to the attic (`radio_first`). Ralf says good evening.
5. Every morning after that the radio says something in the paper, and it knows if something happens in town tomorrow. Dad calls about it (`call_radio`).

Dad was there in 1994, in the audience. Nothing about his Thursday.

## The jar

`TownProjects`: lights across the street (day 18), the fountain on the square (23), the boat on the lake (35), the town clock (45, three minutes slow).
The first visit to each is a short dialogue (`project_*`) with Lisa, Kevin, Sonja and Inga. All five give a brass sign for the shelf.

## The customers' own stories

`CustomerStories`, first in line in the morning, one at a time with at least three days between. `<id>` is said when they leave the device and `<id>_pickup` when they get it back.

- **Fatima** writes a detective novel on her phone, throws it at the ending, and gets it published.
- **Amina** builds a robot called Bolt. He walks in the end, and comes third.
- **Nils** grows a secret pumpkin. The night visitor is Golfen, who sleeps on it.
- **Maja** gets an office job, cries in the chair, quits and walks dogs.
- **Goran** learns his grandson's language in an app, and flies there.
- **Ellen and Otto** play chess with a stranger, who is the other one.
- **Oskar** becomes a father, and stops sleeping.
- **Ines** finds eleven letters behind the sorting shelf, thirty years late. The last one is to the repair shop, from a child with a robot. It isn't from or to Dad.

`ShopMoments`: every third day from day 7 somebody stands in the shop for an hour and a half without anything to repair (`door_*`).

## Left open on purpose


What the sixth ticket ("Thu.") belonged to, what happened on that Thursday, what is in the envelope, and why Dad felt he couldn't ask people in anymore.
The texts fit the suggestion in `ideas.md` section 4, but don't depend on it.

## Where it lives

`src/RepairGame.Core/Story/ForgottenBox.cs` and `SundayCalls.cs`, `LongTable.cs` (rules and numbers), `game/scripts/LongTableView.cs` (the evening),
and `dialogue.json`, from `tin_found` to the end.
`RadioStory.cs`, `CustomerStories.cs`, `ShopMoments.cs`, and `Town/TownProject.cs` and `TownDay.cs`.
