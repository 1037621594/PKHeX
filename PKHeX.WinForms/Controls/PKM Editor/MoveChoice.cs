using System;
using System.Windows.Forms;
using PKHeX.Core;
using PKHeX.Drawing.Misc;

namespace PKHeX.WinForms.Controls;

public partial class MoveChoice : UserControl
{
    private EntityContext Context;
    private readonly ToolTip Tip = new();

    public MoveChoice()
    {
        InitializeComponent();
        CB_Move.InitializeBinding();
    }

    public ushort SelectedMove { get => (ushort)WinFormsUtil.GetIndex(CB_Move); set => CB_Move.SelectedValue = (int)value; }
    public int PP { get => SelectedMove == 0 ? 0 : Util.ToInt32(TB_PP.Text); set => TB_PP.Text = value.ToString(); }
    public int PPUps { get => SelectedMove == 0 ? 0 : CB_PPUps.SelectedIndex; set => LoadClamp(CB_PPUps, value); }
    public bool HideLegality { private get; set; }
    public void SetContext(EntityContext context) => Context = context;

    private void UpdateTypeSprite(int value)
    {
        if (value <= 0)
        {
            PB_Type.Image = null;
            return;
        }

        var type = MoveDetails.GetMoveType((ushort)value, Context);
        PB_Type.Image = TypeSpriteUtil.GetTypeSpriteIconSmall(type);
    }

    /// <summary>
    /// Shows the extra move information (type, category, power, accuracy, PP and description) as a tooltip.
    /// </summary>
    private void UpdateMoveTip(int value)
    {
        if (value <= 0)
        {
            Tip.SetToolTip(CB_Move, string.Empty);
            return;
        }

        var move = (ushort)value;
        var names = GameInfo.Strings.Move;
        var name = move < names.Count ? names[move] : move.ToString();

        var types = GameInfo.Strings.Types;
        var type = MoveDetails.GetMoveType(move, Context);
        var typeName = type < types.Count ? types[type] : string.Empty;

        var detail = MoveDetails.Get(move);
        if (detail is null)
        {
            Tip.SetToolTip(CB_Move, $"{name}  #{move:000}  [{typeName}]");
            return;
        }

        Tip.SetToolTip(CB_Move, string.Join(Environment.NewLine,
            $"{name}  #{move:000}  [{typeName}]  {detail.EnglishName}",
            $"分类: {detail.Category}    威力: {detail.Power}    命中: {detail.Accuracy}    PP: {detail.PP}",
            detail.Description));
    }

    private static void LoadClamp(ComboBox cb, int value)
    {
        var max = cb.Items.Count - 1;
        if (value > max)
            value = max;
        else if (value < -1)
            value = 0;
        cb.SelectedIndex = value;
    }

    public void UpdateLegality(MoveResult move, PKM entity, int i)
    {
        if (HideLegality)
        {
            PB_Triangle.Visible = false;
            return;
        }
        PB_Triangle.Visible = true;
        PB_Triangle.Image = MoveDisplayState.GetMoveImage(!move.Valid, entity, i);
    }

    public void HealPP(PKM pk)
    {
        var move = SelectedMove;
        var up = PPUps;
        if (move == 0)
            PPUps = up = 0;
        PP = pk.GetMovePP(move, up);
    }

    private void CB_Move_SelectedIndexChanged(object sender, EventArgs e)
    {
        var value = WinFormsUtil.GetIndex(CB_Move);
        UpdateTypeSprite(value);
        UpdateMoveTip(value);
    }
}
