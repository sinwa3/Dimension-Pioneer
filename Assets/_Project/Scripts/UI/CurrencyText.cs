/// <summary> GYH : 재화의 양을 아이콘과 숫자로 적은 글을 만든다 </summary>
public static class CurrencyText
{
    // CurrencyIcons의 그림 이름은 CurrencyType과 같게
    public static string Get(CurrencyType type, double amount, bool isShort = false)
    {
        string number = isShort ? $"<color=#FF8D86>{amount:#,0.##}</color>" : $"{amount:#,0.##}";

        return $"<sprite=\"CurrencyIcons\" name=\"{type}\"> {number}";
    }
}
