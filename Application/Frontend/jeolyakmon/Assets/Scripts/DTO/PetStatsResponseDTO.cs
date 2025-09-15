using System;

[Serializable]
public class PetStatsResponseDTO
{
    public long petId;
    public int hp;
    public int atk;
    public int def;
    public int spd;
    public float crit;
    public string updatedAt;
}