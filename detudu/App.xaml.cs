using MySql.Data.MySqlClient;
using Mysqlx.Connection;
using MySqlX.XDevAPI;
using System.Configuration;
using System.Data;
using System.Text;
using System.Windows;
using System.Security.Cryptography;

namespace detudu
{
    public partial class App : Application
    {
        public static string conn { get; private set; } = "Server=localhost;Port=3306;Database=lpdk;Uid=root;Pwd=root;CharSet=utf8mb4;";

        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(conn);
        }
        public static string HashPassword(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }
        public static int CurrentUserId { get; private set; }
        public static int CurrentUserRole { get; private set; } = 2;

        public static bool CheckLogin(string login, string password)
        {
            try
            {
                string hashedPassword = HashPassword(password);
                using (var connection = GetConnection())
                {
                    connection.Open();

                    string sql = "SELECT idusers, role FROM users WHERE name = @name AND password = @password LIMIT 1";

                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@name", login);
                        comm.Parameters.AddWithValue("@password", hashedPassword);

                        object result = comm.ExecuteScalar();
                        using (var reader = comm.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                CurrentUserId = Convert.ToInt32(reader["idusers"]);
                                CurrentUserRole = Convert.ToInt32(reader["role"]);
                                return true;
                            }
                        }
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка БД: {ex.Message}");
                return false;
            }
        }
        public static DataTable GetTasks()
        {
            DataTable table = new DataTable();

            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();

                    // Замени tasks и столбцы на свои названия из MySQL 💕
                    string sql = CurrentUserRole == 1
                ? "SELECT idnotes AS '№', title AS 'Задача', content AS 'Описание', created_at AS 'Дата создания', status AS 'Статус' FROM notes"
                : "SELECT idnotes AS '№', title AS 'Задача', content AS 'Описание', created_at AS 'Дата создания', status AS 'Статус' FROM notes WHERE users_idusers = @userId";

                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        if (CurrentUserRole != 1)
                        {
                            comm.Parameters.AddWithValue("@userId", CurrentUserId);
                        }

                        using (var adapter = new MySqlDataAdapter(comm))
                        {
                            adapter.Fill(table);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить список дел 💔: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return table;
        }
        public static DataTable GetTasks2()
        {
            DataTable table2 = new DataTable();

            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();

                    string sql = CurrentUserRole == 0
                ? "SELECT idusers AS '№', name AS 'Никнейм', role AS 'Роль', password AS 'Пароль' FROM users WHERE role = 1"
                : "SELECT idusers AS '№', name AS 'Никнейм', role AS 'Роль', password AS 'Пароль' FROM users WHERE role = 2";

                    using (var adapter = new MySqlDataAdapter(sql, connection))
                    {
                        adapter.Fill(table2);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить список дел 💔: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return table2;
        }

        public static bool DeleteTask(int id)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string sql = CurrentUserRole == 1
                ? "DELETE FROM notes WHERE idnotes = @id"
                : "DELETE FROM notes WHERE idnotes = @id AND users_idusers = @userId";

                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@id", id);
                        if (CurrentUserRole != 1)
                        {
                            comm.Parameters.AddWithValue("@userId", CurrentUserId);
                        }
                        return comm.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить задачу: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }
        public static bool DeleteTask2(int id)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    int allowedTargetRole = CurrentUserRole == 0 ? 1 : 2;
                    string sql = "DELETE FROM users WHERE idusers = @id AND role = @targetRole";

                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@id", id);
                        comm.Parameters.AddWithValue("@targetRole", allowedTargetRole);
                        return comm.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить задачу: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }
        public static bool AddTask(string title, string content, string status)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string sql = "INSERT INTO notes (title, content, status) VALUES (@title, @content, @status)";

                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@title", title);
                        comm.Parameters.AddWithValue("@content", content);
                        comm.Parameters.AddWithValue("@status", status);

                        return comm.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось добавить задачу: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }
        public static int AddEmptyTask()
        {
            try
            {
                using (var connection = GetConnection())
                {
                
                    connection.Open();

                    // Находим следующий свободный номер
                    string getIdSql = "SELECT IFNULL(MAX(idnotes), 0) + 1 FROM notes";
                    int nextId;
                    using (var idComm = new MySqlCommand(getIdSql, connection))
                    {
                        nextId = Convert.ToInt32(idComm.ExecuteScalar());
                    }

                    // Вставляем новую строку вместе с вычисленным idnotes
                    string sql = "INSERT INTO notes (idnotes, title, content, created_at, status, users_idusers) VALUES (@id, 'Новая задача', '', NOW(), 0, @userId)";
                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@id", nextId);
                        comm.Parameters.AddWithValue("@userId", CurrentUserId);
                        comm.ExecuteNonQuery();
                    }

                    return nextId;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось добавить задачу: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return -1;
            }
        }
        public static int AddEmptyTask2()
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();

                    // Находим следующий свободный номер
                    string getIdSql = "SELECT IFNULL(MAX(idusers), 0) + 1 FROM users";
                    int nextId;
                    using (var idComm = new MySqlCommand(getIdSql, connection))
                    {
                        nextId = Convert.ToInt32(idComm.ExecuteScalar());
                    }

                    int targetRole = CurrentUserRole == 0 ? 1 : 2;
                    string defaultName = targetRole == 1 ? "Новый админ" : "Новый пользователь";

                    string sql = "INSERT INTO users (idusers, name, role, password) VALUES (@id, @name, @role, '')";
                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@id", nextId);
                        comm.Parameters.AddWithValue("@name", defaultName);
                        comm.Parameters.AddWithValue("@role", targetRole);
                        comm.ExecuteNonQuery();
                    }

                    return nextId;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось добавить задачу: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return -1;
            }
        }
        public static bool UpdateTaskField(int id, string columnName, object newValue)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string sql = $"UPDATE notes SET {columnName} = @val WHERE idnotes = @id";

                    using (var comm = new MySqlCommand(sql, connection))
                    {
                        comm.Parameters.AddWithValue("@val", newValue ?? DBNull.Value);
                        comm.Parameters.AddWithValue("@id", id);
                        return comm.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения в БД: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

    }
}
