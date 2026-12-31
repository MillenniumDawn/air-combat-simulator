namespace AirCombatUI
{
    internal sealed class Field : TextBox
    {
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            // After a scaling change Windows draws the border before the field has its new theme, so this draws it again.
            const int themeChanged = 0x031A;
            if (m.Msg == themeChanged) UpdateStyles();
        }
    }
}
