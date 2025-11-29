using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lab03_Bai05
{
    public class Food
    {
        public int Id { get; set; }
        public string FoodName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
    }

    public class FoodsRepository
    {
        private readonly string _connStr;
        public FoodsRepository(string connectionString)
        {
            _connStr = connectionString;
        }

        public int AddFood(string name, string createdBy)
        {
            using (var cn = new SqlConnection(_connStr))
            {
                cn.Open();
                using (var cmd = new SqlCommand("INSERT INTO Foods (FoodName, CreatedBy) OUTPUT INSERTED.Id VALUES (@name, @createdBy)", cn))
                {
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@createdBy", (object)createdBy ?? DBNull.Value);
                    var inserted = cmd.ExecuteScalar();
                    return inserted != null ? Convert.ToInt32(inserted) : 0;
                }
            }
        }

        public void RemoveFood(int id)
        {
            using (var cn = new SqlConnection(_connStr))
            {
                cn.Open();
                using (var cmd = new SqlCommand("DELETE FROM Foods WHERE Id = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<Food> GetAllFoods()
        {
            var list = new List<Food>();
            using (var cn = new SqlConnection(_connStr))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT Id, FoodName, CreatedAt, CreatedBy FROM Foods ORDER BY Id", cn))
                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new Food
                        {
                            Id = rdr.GetInt32(0),
                            FoodName = rdr.GetString(1),
                            CreatedAt = rdr.IsDBNull(2) ? DateTime.Now : rdr.GetDateTime(2),
                            CreatedBy = rdr.IsDBNull(3) ? null : rdr.GetString(3)
                        });
                    }
                }
            }
            return list;
        }

        public List<Food> GetFoodsByCreator(string creator)
        {
            var result = new List<Food>();
            using (var conn = new SqlConnection(_connStr))
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT Id, FoodName, CreatedBy FROM Foods WHERE CreatedBy = @creator", conn))
                {
                    cmd.Parameters.AddWithValue("@creator", creator);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new Food
                            {
                                Id = reader.GetInt32(0),
                                FoodName = reader.GetString(1),
                                CreatedBy = reader.GetString(2)
                            });
                        }
                    }
                }
            }
            return result;
        }
    }
}