using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
#if WINDOWS
    using System.Data.OleDb;
#endif

class Program
{
    private const char sep = ';';

    static void ConnectToAccessAndExportCSV()
    {
#if WINDOWS
        string strAccessConnection = @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=/path/to/Medical.mdb;Jet OLEDB:Database Password=your-password;";
        string directory = @"/path/to/output";
        OleDbConnection connection = null;

        try
        {
            connection = new OleDbConnection(strAccessConnection);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: Failed to create a database connection. \n{0}", ex.Message);
            return;
        }

        try
        {
            connection.Open();
            DoSQLToFile(connection, "visits", directory);
        }
        finally
        {
            connection.Close();
        }

        Console.WriteLine("Completed!");
#else
        string mdbPath = "/Users/georgebourazanis/Projects/ExportCsvFromMdbFile/ExportCsvFromMdbFile/bin/Medical.mdb";
        string directory = "/Users/georgebourazanis/Projects/ExportCsvFromMdbFile/ExportCsvFromMdbFile/bin";

        try
        {
            DoSQLToFileMac(mdbPath, "visits", directory);
            Console.WriteLine("Completed!");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: {0}", ex.Message);
        }
#endif
    }

#if WINDOWS
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    static void DoSQLToFile(OleDbConnection conn, string tablename, string directory)
    {
        //string selectString = @"
        //    SELECT name, 
        //           surname, 
        //           Format([date_of_birth], 'dd/mm/yyyy') AS [dob],
        //           prefix, 
        //           '', 
        //           mobile_1, 
        //           phone_1, 
        //           email_address, 
        //           id_number, 
        //           general_comments, 
        //           mother_name, 
        //           mother_phone, 
        //           father_name, 
        //           father_phone, 
        //           patient_id
        //    FROM PATIENTS_PERSONAL_DATA
        //    ORDER BY [patient_id]";

        string selectString = @"
            SELECT treatment_id, patient_treatment_id,
                   Format([date_time_record_registered], 'dd/mm/yyyy hh:mm') AS [visit_date],
                   '', '', parousa_nosos, treatment_description, diagnosis_description, '',
                   prescription_medication_1_comments + ', ' + prescription_medication_1_daily_dose
            FROM VISITS_and_SERVICES_OFFERED_TO_PATIENTS
            ORDER BY patient_treatment_id";

        string path = Path.Combine(directory, tablename + ".csv");
        var myDataSet = new DataSet();

        using (var command = new OleDbCommand(selectString, conn))
        using (var adapter = new OleDbDataAdapter(command))
        {
            try
            {
                adapter.Fill(myDataSet, tablename);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: Failed to retrieve the required data from the Database.\n{0}", ex.Message);
                throw;
            }
        }

        if (myDataSet.Tables.Count == 0)
        {
            Console.WriteLine("No data returned.");
            return;
        }

        var table = myDataSet.Tables[0];
        Console.WriteLine("{0} columns in {1} table", table.Columns.Count, table.TableName);

        using (var tw = new StreamWriter(path, false, new UTF8Encoding(false)))
        {
            // Headers
            tw.WriteLine(string.Join(sep.ToString(),
                table.Columns.Cast<DataColumn>().Select(dc => dc.ColumnName /*EscapeField(dc.ColumnName)*/)));
            
            // Data
            foreach (DataRow dr in table.Rows)
            {
                tw.WriteLine(string.Join(sep.ToString(),
                    table.Columns.Cast<DataColumn>()
                        .Select(dc => dr[dc] == DBNull.Value ? "" : dr[dc].ToString() /*EscapeField(dr[dc] == DBNull.Value ? "" : dr[dc].ToString())*/)));
            }
        }
    }
#endif

#if !WINDOWS
    static void DoSQLToFileMac(string mdbPath, string tablename, string directory)
    {
        const string sourceTable = "VISITS_and_SERVICES_OFFERED_TO_PATIENTS";

        string? mdbExportPath = new Helpers().FindOnPath("mdb-export");
        if (mdbExportPath == null)
        {
            throw new FileNotFoundException("'mdb-export' was not found. Install mdbtools first, e.g.:\n  brew install mdbtools");
        }

        var psi = new ProcessStartInfo
        {
            FileName = mdbExportPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        psi.ArgumentList.Add("-d");
        psi.ArgumentList.Add(",");
        psi.ArgumentList.Add("-T");
        psi.ArgumentList.Add("%d/%m/%Y %H:%M");
        psi.ArgumentList.Add(mdbPath);
        psi.ArgumentList.Add(sourceTable);

        string stdout, stderr;
        int exitCode;
        using (var process = Process.Start(psi)!)
        {
            stdout = process.StandardOutput.ReadToEnd();
            stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();
            exitCode = process.ExitCode;
        }

        if (exitCode != 0)
        {
            throw new InvalidOperationException($"mdb-export failed (exit code {exitCode}).\n{stderr}");
        }

        var rows = new Helpers().ParseCsv(stdout);
        if (rows.Count == 0)
        {
            throw new InvalidOperationException("No data returned.");
        }

        var header = rows[0];
        int IndexOf(string name)
        {
            int idx = Array.FindIndex(header, h => string.Equals(h, name, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
            {
                throw new InvalidOperationException($"Column '{name}' not found in table '{sourceTable}'.");
            }
            return idx;
        }

        int colTreatmentId = IndexOf("treatment_id");
        int colPatientTreatmentId = IndexOf("patient_treatment_id");
        int colVisitDate = IndexOf("date_time_record_registered");
        int colParousaNosos = IndexOf("parousa_nosos");
        int colTreatmentDescription = IndexOf("treatment_description");
        int colDiagnosisDescription = IndexOf("diagnosis_description");
        int colMed1Comments = IndexOf("prescription_medication_1_comments");
        int colMed1DailyDose = IndexOf("prescription_medication_1_daily_dose");

        string PrescriptionInfo(string[] r)
        {
            string comments = r[colMed1Comments];
            string dose = r[colMed1DailyDose];
            return string.IsNullOrEmpty(comments) || string.IsNullOrEmpty(dose) ? "" : comments + ", " + dose;
        }

        var dataRows = rows.Skip(1)
            .OrderBy(r => long.TryParse(r[colPatientTreatmentId], out var n) ? n : long.MaxValue)
            .ThenBy(r => r[colPatientTreatmentId], StringComparer.Ordinal)
            .Select(r => new[]
            {
                r[colTreatmentId],
                r[colPatientTreatmentId],
                r[colVisitDate],
                "",
                "",
                r[colParousaNosos],
                r[colTreatmentDescription],
                r[colDiagnosisDescription],
                "",
                PrescriptionInfo(r),
            })
            .ToList();

        string path = Path.Combine(directory, tablename + ".csv");
        string[] outputHeader = { "treatment_id", "patient_treatment_id", "visit_date", "", "",
            "parousa_nosos", "treatment_description", "diagnosis_description", "", "prescription_info" };

        Console.WriteLine("{0} columns in {1} table", outputHeader.Length, sourceTable);

        using var tw = new StreamWriter(path, false, new UTF8Encoding(false));
        tw.WriteLine(string.Join(sep.ToString(), outputHeader));

        foreach (var r in dataRows)
        {
            tw.WriteLine(string.Join(sep.ToString(), r));
        }
    }
#endif

    static void Main()
    {
        ConnectToAccessAndExportCSV();
    }
}