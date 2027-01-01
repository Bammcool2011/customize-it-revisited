# 1. Values live in the save, as a list of changes

The original mod stored every value of an edited building. A value added later was then read as 0 from old data and broke the building. It also kept one file for all cities and wrote over it after a failed read.

We store only the values a player changed, in a versioned text format inside the save game. A new value in a later version of the mod is simply absent from old data, so the game's own value stays.

Hotel room prices are stored as hotel price records in the same data, one per changed hotel building, holding the building id, building name and price.
