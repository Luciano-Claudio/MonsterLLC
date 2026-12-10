// Marca o dano que está sendo aplicado AGORA (dentro de TakeDamage) pro texto flutuante: quem sorteia o crítico
// (HeroDamage.Direct, tick de DoT com Cursed Diadem) liga Crit só durante a chamada e desliga logo depois.
public static class DamageTextFlags
{
    public static bool Crit;
}
