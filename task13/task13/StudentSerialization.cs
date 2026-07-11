using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace task13;

public class Subject
{
    public string Name { get; set; } = string.Empty;
    public int Grade { get; set; }
}

public class Student
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    [JsonConverter(typeof(CustomDateTimeConverter))]
    public DateTime BirthDate { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Subject>? Grades { get; set; }

    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
            return false;

        if (BirthDate > DateTime.Now || BirthDate < new DateTime(1900, 1, 1))
            return false;

        if (Grades != null)
        {
            foreach (var subject in Grades)
            {
                if (string.IsNullOrWhiteSpace(subject.Name)) return false;
                if (subject.Grade < 0 || subject.Grade > 100) return false; 
            }
        }

        return true;
    }
}

public class CustomDateTimeConverter : JsonConverter<DateTime>
{
    private const string Format = "yyyy-MM-dd";

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? dateStr = reader.GetString();
        if (DateTime.TryParseExact(dateStr, Format, null, System.Globalization.DateTimeStyles.None, out DateTime date))
        {
            return date;
        }
        throw new JsonException($"Неверный формат даты. Ожидается формат: {Format}");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString(Format));
    }
}

public static class JsonSerializationHelper
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
    };

    public static string SerializeStudent(Student student)
    {
        return JsonSerializer.Serialize(student, Options);
    }

    public static Student? DeserializeStudent(string json)
    {
        var student = JsonSerializer.Deserialize<Student>(json, Options);

        if (student != null && !student.IsValid())
        {
            throw new ArgumentException("Десериализованные данные студента не прошли валидацию.");
        }

        return student;
    }

    public static void SaveToFile(string filePath, Student student)
    {
        string json = SerializeStudent(student);
        File.WriteAllText(filePath, json);
    }

    public static Student? LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath)) return null;
        string json = File.ReadAllText(filePath);
        return DeserializeStudent(json);
    }
}
