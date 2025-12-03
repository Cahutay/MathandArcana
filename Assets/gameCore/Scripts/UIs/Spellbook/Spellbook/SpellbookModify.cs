using NUnit.Framework;
using TMPro;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Globalization;
using System.Linq;

public class SpellbookModify : MonoBehaviour
{
    [SerializeField] Image mSpellIcon;
    [SerializeField] TextMeshProUGUI mSpellName;
    [SerializeField] TMP_InputField EquationDisplay;

    [SerializeField] TextMeshProUGUI EquationResult;
    [SerializeField] TextMeshProUGUI Damage;
    [SerializeField] TextMeshProUGUI Manacost;

    [SerializeField] List<Spellbookmodifyslots> mslots = new List<Spellbookmodifyslots>();
    [SerializeField] int unlockedSlots = 3;
    private SpellInstance currentSpell;
    [SerializeField] inventoryTab inventoryTab;

    private string lastEquation = "";

    public void Start()
    {
        for (int i = 0; i < mslots.Count; i++)
        {
            if (i < unlockedSlots)
            {
                mslots[i].unlockSlot();
            }
            else
            {
                mslots[i].visualUpdate();
            }
        }

        if (EquationDisplay != null)
        {
            EquationDisplay.onValueChanged.AddListener(OnEquationChanged);
        }
    }

    void OnDestroy()
    {
        if (EquationDisplay != null)
            EquationDisplay.onValueChanged.RemoveListener(OnEquationChanged);
    }

    private void OnEquationChanged(string text)
    {
        // If input is empty, clear modify slots
        if (string.IsNullOrWhiteSpace(text))
        {
            EquationResult.text = "";
            ClearModifySlots();  // <-- only clear when empty
            return;
        }

        // Only try to populate modify slots if equation is valid
        if (TryEvaluateEquation(text, out _))
        {
            TryAutoPopulateSlotsFromEquation(text); // populate without clearing everything
        }

        // Evaluate the equation for display
        if (TryEvaluateEquation(text, out float result))
        {
            EquationResult.text = result.ToString("F2", CultureInfo.InvariantCulture);
        }
        else
        {
            EquationResult.text = "1X";
        }
    }



    void Update()
    {
        if (EquationDisplay != null && EquationDisplay.isFocused)
            return;

        string currentEquation = getSlotRunes().Trim();

        if (currentEquation != lastEquation)
        {
            lastEquation = currentEquation;
            EquationDisplay.text = currentEquation;

            if (!string.IsNullOrWhiteSpace(currentEquation))
            {
                if (TryEvaluateEquation(currentEquation, out float result))
                {
                    EquationResult.text = result.ToString("F2", CultureInfo.InvariantCulture);
                }
                else
                {
                    EquationResult.text = "2X";
                }
            }
            else
            {
                EquationResult.text = "";
            }
        }
    }

    public void setspellModify(SpellInstance spellToModify)
    {
        if (spellToModify == null)
        {
            Debug.Log("rror");
            return;
        }
        currentSpell = spellToModify;
        mSpellIcon.sprite = spellToModify.spell.icon;
        mSpellIcon.color = Color.white;
        mSpellName.text = spellToModify.spell.name;
        Damage.text = spellToModify.spell.damage.ToString();
        Manacost.text = spellToModify.spell.manaCost.ToString();

        inventoryTab.openInv(true);
    }

    public string getSlotRunes()
    {
        string runes = "";

        foreach (var slot in mslots)
        {
            if (slot.IsLocked) continue;
            var holder = slot.GetComponentInChildren<itemHolder>();
            if (holder == null || (!holder.itemdata.symbolData.HasValue && !holder.itemdata.valueData.HasValue))
                continue;

            if (holder.itemdata.symbolData.HasValue)
                runes += holder.GetSymbolString(holder.itemdata.symbolData.Value) + " ";
            else if (holder.itemdata.valueData.HasValue)
                runes += holder.itemdata.valueData + " ";
        }
        return runes;
    }

    private bool TryEvaluateEquation(string equi, out float result)
    {
        result = 0f;
        if (string.IsNullOrWhiteSpace(equi))
            return false;

        // unify minus glyphs and remove extra spaces
        string input = equi.Trim().Replace("−", "-");
        input = System.Text.RegularExpressions.Regex.Replace(input, @"\s+", "");

        try
        {
            // Regex: match numbers (including negatives) or operators
            // (?<!\d)-?\d+(\.\d+)? -> matches negative numbers only if '-' is not preceded by a digit
            var matches = System.Text.RegularExpressions.Regex.Matches(input, @"(?<!\d)-?\d+(\.\d+)?|[+\-*/]");

            List<string> tokens = matches.Cast<System.Text.RegularExpressions.Match>()
                                        .Select(m => m.Value)
                                        .ToList();

            if (tokens.Count < 3) return false; // must be number operator number

            // Validate token pattern: number operator number ...
            for (int i = 0; i < tokens.Count; i++)
            {
                if (i % 2 == 0) // number
                {
                    if (!float.TryParse(tokens[i], NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                        return false;
                }
                else // operator
                {
                    string op = tokens[i];
                    if (op != "+" && op != "-" && op != "*" && op != "/")
                        return false;
                }
            }

            if (tokens.Count % 2 == 0) return false; // must end with number

            // Compute using DataTable
            string computeStr = string.Join("", tokens); // no spaces needed
            System.Data.DataTable table = new System.Data.DataTable();
            object computeResult = table.Compute(computeStr, "");

            if (computeResult != null && float.TryParse(computeResult.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                result = parsed;
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }



    public void confirmModify()
    {
        if (currentSpell == null) return;

        string equationFromSlots = getSlotRunes().Trim();

        if (!TryEvaluateEquation(equationFromSlots, out float eqValue))
        {
            Debug.LogWarning("Cannot confirm modify: equation invalid.");
            EquationResult.text = "X";
            return;
        }

        List<string> tokens = TokenizeEquation(equationFromSlots);
        if (!HasRequiredRunes(tokens))
        {
            Debug.LogWarning("Cannot confirm modify: missing runes.");
            EquationResult.text = "X";
            return;
        }

        // Consume runes
        inventoryTab.Instance.consumeRunesForTokens(tokens);

        // Clear modify slot holders
        foreach (var slot in mslots)
        {
            var holder = slot.GetComponentInChildren<itemHolder>();
            if (holder != null)
            {
                inventoryTab.Instance.UnregisterItemInModifySlot(holder);
                Destroy(holder.gameObject);
            }
        }
        inventoryTab.Instance.itemsInModifySlots.Clear();
        inventoryTab.Instance.RefreshInventory();

        // Apply spell modification
        currentSpell.SetModifiedDamage(eqValue);
        currentSpell.isModified = true;

        Spellbar.spellbarInstance?.RefreshSpellbar();

        EquationDisplay.text = "";
        EquationResult.text = "";
    }

    // CORE: Only populate modify slots if equation is valid
    private bool TryAutoPopulateSlotsFromEquation(string raw)
    {
        if (inventoryTab == null) return false;

        string eq = raw.Trim().Replace("−", "-");
        eq = System.Text.RegularExpressions.Regex.Replace(eq, @"(?<=^)-(?=\d)", "NEG_");
        eq = System.Text.RegularExpressions.Regex.Replace(eq, @"(?<=[+\-*/])-(?=\d)", "NEG_");

        // Add spaces around operators
        eq = eq.Replace("+", " + ").Replace("-", " - ").Replace("*", " * ").Replace("/", " / ");
        eq = eq.Replace("NEG_", "-");

        string[] tokens = eq.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 1) return false;

        List<Spellbookmodifyslots> openSlots = mslots.FindAll(s => !s.IsLocked);
        if (tokens.Length > openSlots.Count) return false;

        List<itemHolder> reserved = new List<itemHolder>(inventoryTab.itemsInModifySlots);

        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            var slot = openSlots[i];
            var cur = slot.GetComponentInChildren<itemHolder>();

            // Skip if the current holder already matches token (numbers OR operators)
            if (cur != null && MatchHolderToToken(cur, tok))
            {
                reserved.Add(cur); // mark as used
                continue;
            }

            // Find holder for both numbers and operators
            var newHolder = inventoryTab.Instance.FindHolderInInventoryByToken(tok, reserved);
            if (newHolder == null)
            {
                Debug.LogWarning($"No rune found in inventory for token '{tok}'");
                return false;
            }

            // Move old holder back if exists
            if (cur != null)
            {
                inventoryTab.Instance.UnregisterItemInModifySlot(cur);
                Transform empty = inventoryTab.Instance.GetFirstEmptyInventorySlotTransform();
                cur.transform.SetParent(empty);
                cur.transform.localPosition = Vector3.zero;
                cur.parentAftDrag = empty;
            }

            // Place new holder in slot
            newHolder.transform.SetParent(slot.transform);
            newHolder.transform.localPosition = Vector3.zero;
            newHolder.parentAftDrag = slot.transform;
            inventoryTab.Instance.RegisterItemInModifySlot(newHolder);
            reserved.Add(newHolder);
        }

        inventoryTab.Instance.RefreshInventory();
        return true;
    }




    private List<string> TokenizeEquation(string equation)
    {
        List<string> tokens = new List<string>();
        if (string.IsNullOrWhiteSpace(equation)) return tokens;

        string eq = equation.Trim().Replace("−", "-");

        // Regex: match either a number (with optional negative) or an operator
        var matches = System.Text.RegularExpressions.Regex.Matches(eq, @"-?\d+(\.\d+)?|[+\-*/]");

        foreach (System.Text.RegularExpressions.Match m in matches)
            tokens.Add(m.Value);

        return tokens;
    }

    private bool HasRequiredRunes(List<string> tokens)
    {
        Dictionary<string, int> needed = new Dictionary<string, int>();

        // Count only number tokens (skip operators)
        foreach (string token in tokens)
        {
            if (token == "+" || token == "-" || token == "*" || token == "/") continue;

            if (!needed.ContainsKey(token))
                needed[token] = 0;

            needed[token]++;
        }

        // Track usage in modify slots
        Dictionary<itemHolder, bool> usedHolders = new Dictionary<itemHolder, bool>();

        foreach (var slot in mslots)
        {
            if (slot.IsLocked) continue;
            var holder = slot.GetComponentInChildren<itemHolder>();
            if (holder == null) continue;

            foreach (var token in needed.Keys.ToList())
            {
                if (needed[token] <= 0) continue;
                if (MatchHolderToToken(holder, token) && !usedHolders.ContainsKey(holder))
                {
                    needed[token]--;
                    usedHolders[holder] = true;
                    break;
                }
            }
        }

        // Check inventory for remaining needed tokens
        foreach (var kv in needed)
        {
            string token = kv.Key;
            int remaining = kv.Value;
            if (remaining <= 0) continue;

            int countInInventory = inventoryTab.Instance.GetRuneCount(token);
            if (countInInventory < remaining)
            {
                Debug.LogWarning($"Not enough runes for token '{token}'");
                return false;
            }
        }

        return true;
    }

    private bool MatchHolderToToken(itemHolder h, string token)
    {
        if (h == null || h.itemdata == null) return false;

        // Operator rune
        if (h.itemdata.symbolData.HasValue)
        {
            string sym = h.GetSymbolString(h.itemdata.symbolData.Value);
            return sym == token; // now works for + - * /
        }

        // Number rune
        if (h.itemdata.valueData.HasValue)
        {
            if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int tokInt))
            {
                return h.itemdata.valueData.Value == tokInt;
            }
            if (float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float tokFloat))
            {
                return Mathf.Approximately(h.itemdata.valueData.Value, tokFloat);
            }
        }

        return false;
    }


    private void ClearModifySlots()
    {
        foreach (var slot in mslots)
        {
            var holder = slot.GetComponentInChildren<itemHolder>();
            if (holder != null)
            {
                inventoryTab.Instance.UnregisterItemInModifySlot(holder);
                Destroy(holder.gameObject);
            }
        }
        inventoryTab.Instance.itemsInModifySlots.Clear();
        inventoryTab.Instance.RefreshInventory();
    }

}
