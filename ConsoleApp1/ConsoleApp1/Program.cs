using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using MySql.Data.MySqlClient;

namespace CarsImporter
{
    public class Car
    {
        public string firm { get; set; }
        public string model { get; set; }
        public int year { get; set; }
        public int power { get; set; }
        public string color { get; set; }
        public decimal price { get; set; }
    }

    public class Dealer
    {
        public string Name { get; set; }
        public string City { get; set; }
        public string Address { get; set; }
        public string Area { get; set; }
        public decimal Rating { get; set; }
    }

    class Program
    {
        static void Main()
        {
            string connectionString = "Server=localhost;Database=carsdb;User ID=root;Password=ufdyjtl;";
            string carsPath = "cars.json";
            string dealersPath = "dealers.json";

            // === Чтение JSON ===
            var carsData = JsonSerializer.Deserialize<Dictionary<string, List<Car>>>(File.ReadAllText(carsPath));
            var dealers = JsonSerializer.Deserialize<List<Dealer>>(File.ReadAllText(dealersPath));

            if (carsData == null || !carsData.ContainsKey("cars") || dealers == null)
            {
                Console.WriteLine("Ошибка чтения JSON данных.");
                return;
            }

            var cars = carsData["cars"];

            using (var connection = new MySqlConnection(connectionString))
            {
                connection.Open();

                // === Добавляем дилеров ===
                List<int> dealerIds = new List<int>();

                foreach (var dealer in dealers)
                {
                    string dealerQuery = @"INSERT INTO dealers (name, city, address, area, rating)
                                           VALUES (@name, @city, @address, @area, @rating);
                                           SELECT LAST_INSERT_ID();";

                    using (var cmd = new MySqlCommand(dealerQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@name", dealer.Name);
                        cmd.Parameters.AddWithValue("@city", dealer.City);
                        cmd.Parameters.AddWithValue("@address", dealer.Address);
                        cmd.Parameters.AddWithValue("@area", dealer.Area);
                        cmd.Parameters.AddWithValue("@rating", dealer.Rating);

                        int newId = Convert.ToInt32(cmd.ExecuteScalar());
                        dealerIds.Add(newId);
                    }
                }

                Console.WriteLine($"✅ Добавлено {dealerIds.Count} дилеров.");

                // === Добавляем автомобили и связываем с дилерами ===
                Random rand = new Random();

                foreach (var car in cars)
                {
                    int randomDealerId = dealerIds[rand.Next(dealerIds.Count)];

                    string carQuery = @"INSERT INTO cars (firm, model, year, power, color, price, dealer_id)
                                        VALUES (@firm, @model, @year, @power, @color, @price, @dealer_id)";

                    using (var cmd = new MySqlCommand(carQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@firm", car.firm);
                        cmd.Parameters.AddWithValue("@model", car.model);
                        cmd.Parameters.AddWithValue("@year", car.year);
                        cmd.Parameters.AddWithValue("@power", car.power);
                        cmd.Parameters.AddWithValue("@color", car.color);
                        cmd.Parameters.AddWithValue("@price", car.price);
                        cmd.Parameters.AddWithValue("@dealer_id", randomDealerId);

                        cmd.ExecuteNonQuery();
                    }
                }

                Console.WriteLine($"✅ Импорт завершён. Добавлено {cars.Count} автомобилей.");
            }

            Console.WriteLine("Готово! Можно проверять базу 🚗");
        }
    }
}
