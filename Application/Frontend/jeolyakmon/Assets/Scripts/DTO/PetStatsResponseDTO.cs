using System;

[Serializable]
public class PetStatsResponseDTO
{
    public long petId;
    public int hp;
    public int atk;
    public int def;
    public int spd;
    public int crit;
    public string updatedAt;
}