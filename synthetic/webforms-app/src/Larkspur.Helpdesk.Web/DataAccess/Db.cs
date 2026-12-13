using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace Larkspur.Helpdesk.Web.DataAccess
{
    /// <summary>Plain ADO.NET. Every query in the application goes through one of these methods.</summary>
    public static class Db
    {
        public static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["Helpdesk"].ConnectionString; }
        }

        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static DataTable Table(string sql, params SqlParameter[] parameters)
        {
            return Fill(sql, CommandType.Text, parameters).Tables[0];
        }

        public static DataTable Procedure(string name, params SqlParameter[] parameters)
        {
            return Fill(name, CommandType.StoredProcedure, parameters).Tables[0];
        }

        public static DataSet ProcedureSet(string name, params SqlParameter[] parameters)
        {
            return Fill(name, CommandType.StoredProcedure, parameters);
        }

        public static DataRow Row(string sql, params SqlParameter[] parameters)
        {
            var table = Table(sql, parameters);
            return table.Rows.Count == 0 ? null : table.Rows[0];
        }

        public static int Execute(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                connection.Open();
                var value = command.ExecuteScalar();
                return value == DBNull.Value ? null : value;
            }
        }

        private static DataSet Fill(string text, CommandType type, SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(text, connection) { CommandType = type })
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddRange(parameters);
                var set = new DataSet();
                adapter.Fill(set);
                if (set.Tables.Count == 0)
                {
                    set.Tables.Add(new DataTable());
                }

                return set;
            }
        }
    }
}
