using UnityEngine;

public class RecentPoints : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;

    [Header("Bonus")]
    [SerializeField] private bool clearOnPay = true;

    private int total;

    public int Points => total;

    private void OnValidate()
    {
        if (game == null) game = GetComponent<PinballGame>();
        if (run == null) run = GetComponent<PinballRun>();
    }

    private void Start()
    {
        run.RoundBegan += Clear;
    }

    private void OnDestroy()
    {
        if (run != null) run.RoundBegan -= Clear;
    }

    public void AddPoints(int amount)
    {
        if (amount <= 0) return;
        total += amount;
    }

    public int CalculateBonus(float factor)
    {
        return Mathf.RoundToInt(total * factor);
    }

    public int Pay(float factor)
    {
        int bonus = CalculateBonus(factor);
        if (clearOnPay) Clear();

        if (bonus <= 0) return 0;

        game.AddBonusScore(bonus);
        return bonus;
    }

    public void ResetWindow()
    {
        Clear();
    }

    private void Clear()
    {
        total = 0;
    }
}