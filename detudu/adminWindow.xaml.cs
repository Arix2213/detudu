using MySqlX.XDevAPI.Relational;
using System;
using System.Collections.Generic;
using System.Data;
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
    /// <summary>
    /// Логика взаимодействия для adminWindow.xaml
    /// </summary>
    public partial class adminWindow : Window
    {
        public adminWindow()
        {
            InitializeComponent();
            LoadTask2();
        }
        private void LoadTask2()
        {
            tabl2.ItemsSource = App.GetTasks2().DefaultView;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (tabl2.SelectedItem is DataRowView row)
            {
                int id = Convert.ToInt32(row["№"]);

                if (App.DeleteTask2(id))
                {
                    row.Row.Delete();
                    tabl2.ItemsSource = App.GetTasks2().DefaultView;
                }
            }
            else
            {
                MessageBox.Show("Сначала выберите строку для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            int newId = App.AddEmptyTask2();

            if (newId > 0)
            {
                // Обновляем таблицу
                tabl2.ItemsSource = App.GetTasks2().DefaultView;

                // Находим новую строку, выделяем её и начинаем редактирование
                foreach (DataRowView row in tabl2.Items)
                {
                    if (Convert.ToInt32(row["№"]) == newId)
                    {
                        tabl2.SelectedItem = row;
                        tabl2.ScrollIntoView(row);
                        tabl2.CurrentCell = new DataGridCellInfo(row, tabl2.Columns[1]);
                        tabl2.BeginEdit();
                        break;
                    }
                }
            }
        }
        private void tabl2_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit && e.Row.Item is DataRowView row)
            {
                string header = e.Column.Header.ToString();
                if (header == "№") return;

                if (e.EditingElement is TextBox textBox)
                {
                    int id = Convert.ToInt32(row["№"]);
                    string enteredText = textBox.Text;

                    // Если редактировался столбец "Пароль" — вызываем твой готовый App.HashPassword
                    if (header == "Пароль" && !string.IsNullOrEmpty(enteredText))
                    {
                        enteredText = App.HashPassword(enteredText);
                        textBox.Text = enteredText;
                    }

                    // Определяем имя столбца в БД
                    string dbColumn = header == "Никнейм" ? "name" :
                                      header == "Роль" ? "role" : "password";

                    using (var connection = App.GetConnection())
                    {
                        connection.Open();
                        string sql = $"UPDATE users SET {dbColumn} = @val WHERE idusers = @id";

                        using (var comm = new MySql.Data.MySqlClient.MySqlCommand(sql, connection))
                        {
                            comm.Parameters.AddWithValue("@val", enteredText);
                            comm.Parameters.AddWithValue("@id", id);
                            comm.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
    
}
