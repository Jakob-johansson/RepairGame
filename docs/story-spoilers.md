# Story spoilers

What happens in the story events, and where the pieces are. Don't read this before playing them.

## Chapter 2: The long table

1. **The tin.** Once the player has met Sune, something falls down in the storage room. Behind the shelf is Inga's cake tin,
   with Dad's drawing of "the long table" and a sealed envelope marked "Thursday".
2. **Inga** (in town) gets her tin back, and tells the player to ask around. Sune finds out that he was innocent all along.
3. **Asking around.** Nine people can say yes, four are enough. Everybody has to have introduced themselves first.
4. **The note** goes up on the notice board: for the same evening if the shop hasn't opened yet, otherwise for the next.
5. **The evening.** After closing, push the counter aside in the shop. Greet everybody, then talk to Inga. The phone rings: it's Dad.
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

Yasmin, Axel and Linnea, on Wednesday evenings once `YouthDoors` is bought. Six evenings in order (`youth_1` to `youth_6`), then small ones that repeat:
the toaster, Linnea's grandfather's phone, the one Axel broke and owned up to, Yasmin's place at the technical school, and the lamp of eleven phones.

## Memories on old phones

Six of them (`PhoneMemories`), each belonging to one of the everyday customers: Sonja's bench, Tariq's song, Bengt's bread, Ellen's chess, Otto's boat, Maja's walk.

## The last evening of the year

Day 56 after closing. Everybody the player has met stands around a tree in the road, with one line each (`When: YearEnd`), Viggo only if there is peace.
The tree sums up the year in four or five pages (`YearEnd.Pages`), built from what the player has done. Whoever goes to bed instead gets the pages there.
Nothing about Dad's Thursday is said. When the secret is decided, this evening is a good place for it.

## Left open on purpose


What the sixth ticket ("Thu.") belonged to, what happened on that Thursday, what is in the envelope, and why Dad felt he couldn't ask people in anymore.
The texts fit the suggestion in `ideas.md` section 4, but don't depend on it.

## Where it lives

`src/RepairGame.Core/Story/ForgottenBox.cs` and `SundayCalls.cs`, `LongTable.cs` (rules and numbers), `game/scripts/LongTableView.cs` (the evening),
and `dialogue.json`, from `tin_found` to the end.
