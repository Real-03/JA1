using System;
using System.Collections.Generic;
using System.Text;

public static class MoneySpeech
{
  static readonly string[] Units = { "zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove" };
  static readonly string[] Teens = { "dez", "onze", "doze", "treze", "catorze", "quinze", "dezasseis", "dezassete", "dezoito", "dezanove" };
  static readonly string[] Tens = { "", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa" };
  static readonly string[] Hundreds = { "", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos" };

  public static string Euros(long value)
  {
    long abs = Math.Abs(value);
    string words = Number(abs);
    if (value < 0)
      words = "menos " + words;

    string unit;
    if (abs == 1)
      unit = " euro";
    else if (abs >= 1000000 && abs % 1000000 == 0)
      unit = " de euros";
    else
      unit = " euros";

    return words + unit;
  }

  public static string Number(long n)
  {
    if (n == 0)
      return "zero";

    long millions = n / 1000000;
    long thousands = n / 1000 % 1000;
    long units = n % 1000;

    var sb = new StringBuilder();
    if (millions > 0)
      AppendGroup(sb, millions, millions == 1 ? "um milhão" : Below1000(millions) + " milhões");
    if (thousands > 0)
      AppendGroup(sb, thousands, thousands == 1 ? "mil" : Below1000(thousands) + " mil");
    if (units > 0)
      AppendGroup(sb, units, Below1000(units));

    return sb.ToString();
  }

  static void AppendGroup(StringBuilder sb, long groupValue, string text)
  {
    if (sb.Length > 0)
    {
      bool joinWithE = groupValue < 100 || groupValue % 100 == 0;
      sb.Append(joinWithE ? " e " : " ");
    }
    sb.Append(text);
  }

  static string Below1000(long n)
  {
    var parts = new List<string>();

    long hundreds = n / 100;
    long rest = n % 100;

    if (hundreds > 0)
      parts.Add(hundreds == 1 && rest == 0 ? "cem" : Hundreds[hundreds]);

    if (rest >= 20)
    {
      parts.Add(Tens[rest / 10]);
      if (rest % 10 > 0)
        parts.Add(Units[rest % 10]);
    }
    else if (rest >= 10)
    {
      parts.Add(Teens[rest - 10]);
    }
    else if (rest > 0)
    {
      parts.Add(Units[rest]);
    }

    return string.Join(" e ", parts);
  }
}