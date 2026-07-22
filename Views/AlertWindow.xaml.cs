using System;
using System.Windows;

namespace GPN600_001_Testtool.Views
{
    /// <summary>
    /// Modal alert window used to prompt the operator/cardholder for an action on the device
    /// (e.g. "enter PIN on keypad", "swipe card on mag-stripe head"). The owner closes it via
    /// CloseSafe() when the underlying wait ends (swipe captured, PIN entered, or Dismiss).
    /// </summary>
    public partial class AlertWindow : Window
    {
        /// <summary>
        /// Invoked when the operator clicks Dismiss. Owners use it to cancel the underlying
        /// device operation (e.g. abort the Capture PAN swipe wait or the PIN-entry poll),
        /// not just close the window.
        /// </summary>
        public Action OnDismiss { get; set; }

        public AlertWindow()
        {
            InitializeComponent();
        }

        public void SetContent(string header, string message, string glyph = "!")
        {
            HeaderText.Text = header;
            MessageText.Text = message;
            IconGlyph.Text = glyph;
        }

        public void SetIndefiniteStatus(string status)
        {
            StatusText.Text = status;
        }

        public void CloseSafe()
        {
            if (IsLoaded) Close();
        }

        private void DismissButton_Click(object sender, RoutedEventArgs e)
        {
            OnDismiss?.Invoke();
            CloseSafe();
        }
    }
}
