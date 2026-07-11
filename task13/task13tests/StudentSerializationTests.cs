using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using task13;

namespace task13tests;

public class StudentSerializationTests
{
    [Fact]
    public void Student_Serialization_ShouldFormatDateAndIgnoreNulls()
    {
        var student = new Student
        {
            FirstName = "Алина",
            LastName = "Новикова",
            BirthDate = new DateTime(2004, 5, 15),
            Grades = null
        };

        string json = JsonSerializationHelper.SerializeStudent(student);

        Assert.Contains("\"BirthDate\": \"2004-05-15\"", json);
        Assert.DoesNotContain("Grades", json);
    }

    [Fact]
    public void Student_Deserialization_ValidJson_ShouldReturnCorrectObject()
    {
        string json = "{\n  \"FirstName\": \"Иван\",\n  \"LastName\": \"Петров\",\n  \"BirthDate\": \"2002-11-23\"\n}";
        var student = JsonSerializationHelper.DeserializeStudent(json);

        Assert.NotNull(student);
        Assert.Equal("Иван", student.FirstName);
        Assert.Equal(2002, student.BirthDate.Year);
        Assert.Equal(11, student.BirthDate.Month);
        Assert.Equal(23, student.BirthDate.Day);
    }

    [Fact]
    public void Student_Deserialization_InvalidData_ShouldThrowException()
    {
        string json = "{\n  \"FirstName\": \"Петр\",\n  \"LastName\": \"Иванов\",\n  \"BirthDate\": \"2003-01-01\",\n  \"Grades\": [\n    {\n      \"Name\": \"Математика\",\n      \"Grade\": 150\n    }\n  ]\n}";
        Assert.Throws<ArgumentException>(() => JsonSerializationHelper.DeserializeStudent(json));
    }

    [Fact]
    public void Student_FileSaveAndLoad_ShouldPreserveData()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), "student_test.json");
        var student = new Student
        {
            FirstName = "Анна",
            LastName = "Сергеева",
            BirthDate = new DateTime(2001, 10, 10),
            Grades = new List<Subject> { new() { Name = "Физика", Grade = 95 } }
        };

        JsonSerializationHelper.SaveToFile(tempFile, student);
        var loadedStudent = JsonSerializationHelper.LoadFromFile(tempFile);

        Assert.NotNull(loadedStudent);
        Assert.Equal(student.FirstName, loadedStudent.FirstName);
        Assert.Equal(student.LastName, loadedStudent.LastName);
        Assert.Single(loadedStudent.Grades!);
        Assert.Equal(95, loadedStudent.Grades![0].Grade);

        if (File.Exists(tempFile)) File.Delete(tempFile);
    }
}
