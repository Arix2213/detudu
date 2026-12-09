using MySql.Data.MySqlClient;
using MySql.Data;
using System;
using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace detudu
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadTasks();
            if (App.CurrentUserRole == 0 || App.CurrentUserRole == 1)
            {
                Abut.Visibility = Visibility.Visible;
            }
        }
        private void LoadTasks()
        {   
            tabl.ItemsSource = App.GetTasks().DefaultView;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (tabl.SelectedItem is DataRowView row)
            {
                int id = Convert.ToInt32(row["№"]);
                
                if (App.DeleteTask(id))
                {
                    row.Row.Delete();
                    tabl.ItemsSource = App.GetTasks().DefaultView;
                }
            }
            else
            {
                MessageBox.Show("Сначала выберите строку для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            }

        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            int newId = App.AddEmptyTask();

            if (newId > 0)
            {
                // Обновляем таблицу
                tabl.ItemsSource = App.GetTasks().DefaultView;

                // Находим новую строку, выделяем её и начинаем редактирование
                foreach (DataRowView row in tabl.Items)
                {
                    if (Convert.ToInt32(row["№"]) == newId)
                    {
                        tabl.SelectedItem = row;
                        tabl.ScrollIntoView(row);
                        tabl.CurrentCell = new DataGridCellInfo(row, tabl.Columns[1]);
                        tabl.BeginEdit();
                        break;
                    }
                }
            }
        }
        private void TasksDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit && e.Row.Item is DataRowView row)
            {
                int id = Convert.ToInt32(row["№"]);
                string header = e.Column.Header.ToString();

                // Получаем новый текст из редактируемой ячейки
                if (e.EditingElement is TextBox textBox)
                {
                    string newValue = textBox.Text;

                    // Сопоставляем русский заголовок столбца с именем колонки в MySQL
                    string dbColumn = header switch
                    {
                        "Задача" => "title",
                        "Описание" => "content",
                        "Статус" => "status",
                        _ => null
                    };

                    if (dbColumn != null)
                    {
                        App.UpdateTaskField(id, dbColumn, newValue);
                    }
                }
            }
        }

        private void Abut_Click(object sender, RoutedEventArgs e)
        {
            //adminWindow adminmain = new adminWindow();
            //adminmain.Show();
            MessageBox.Show("Выполнен вход в админ панель");
        }
    }
}