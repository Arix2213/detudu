using Org.BouncyCastle.Tls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace detudu
{
    public partial class avtor : Window
    {
        public avtor()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string log = log1.Text.Trim();
            string pass = log2.Text.Trim();

            if (App.CheckLogin(log, pass))
            {
                //MainWindow main = new MainWindow();
                //main.Show();
                //this.Close();
                MessageBox.Show("Вы успешно авторизовались");
            }
            else
            {
                MessageBox.Show("Неправильный логин или пароль");
            }
        }
    }
}
