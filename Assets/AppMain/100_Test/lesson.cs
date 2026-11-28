using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using Unity.VisualScripting;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.TextCore.Text;

class Book
{
    public string Title { get; }
    public string Writer { get; }
    public bool isBorrowed { get; set; }

    public Book(string title, string writer)
    {
        Title = title;
        Writer = writer;
        isBorrowed = false;
    }

    public void Info()
    {
        string status = "";
        if (isBorrowed)
        {
            status = "貸し出し中";
        }
        else
        {
            status = "利用可能";
        }
        // status = isBorrowed ? "貸し出し中" : "利用可能";
        // ifを使わずにこのように書くこともできる
        Debug.Log($"タイトル:{Title}, 著者:{Writer}, 状態:{status}");
    }
}

class Library
{
    private List<Book> books;

    public Library()
    {
        books = new List<Book>();
    }

    public Book Search(string title)
    {
        for (int i = 0; i < books.Count; i++)
        {
            if (books[i].Title == title)
            {
                return books[i];
            }
        }

        Debug.Log("該当する本が見つかりません");
        return null;
    }

    public void Borrow(string title)
    {
        Book book = Search(title);
        if (book == null)
        {
            return;
        }

        if (book.isBorrowed == false)
        {
            book.isBorrowed = true;
            Debug.Log(book.Title + "を借りました");
        }
        else
        {
            Debug.Log(book.Title + "は既に借りられています");
        }
    }

    public void Return(string title)
    {
        Book book = Search(title);
        if (book == null)
        {
            return;
        }

        if (book.isBorrowed == true)
        {
            book.isBorrowed = false;
            Debug.Log(book.Title + "を返しました");
        }
        else
        {
            Debug.Log(book.Title + "は既に返却されています");
        }
    }

    public void Add(Book book)
    {
        books.Add(book);
    }

    public void ShowAllBooks()
    {
        Debug.Log("蔵書一覧　全" + books.Count + "冊");

        for (int i = 0; i < books.Count; i++)
        {
            books[i].Info();
        }

        // foreach (var book in books)
        // {
        //     book.Info();
        // }
        // foreachを使うと配列やリストから一つずつ要素を取り出してループできる
        // やっていることは上のfor文と同じ
    }
}



class Character
{
    public string Name { get; set; }
    public int HP { get; set; }
    public int AttackPower { get; set; }

    public Character(string name, int hp, int attackPower)
    {
        Name = name;
        HP = hp;
        AttackPower = attackPower;
    }

    public void Attack()
    {
        Debug.Log($"{Name}の攻撃! {AttackPower}のダメージ！");
    }

    public virtual void ShowStatus()
    {
        Debug.Log($"名前：{Name}　HP：{HP}　攻撃力：{AttackPower}");
    }
}

class Warrior : Character
{
    public Warrior(string name) : base(name, 150, 30)
    {

    }

    public override void ShowStatus()
    {
        Debug.Log($"職業：戦士　名前：{Name}　HP：{HP}　攻撃力：{AttackPower}");
    }

    public void PowerStrike()
    {
        Debug.Log($"{Name}の強打！　{AttackPower * 2}の大ダメージ！");
    }
}

class Mage : Character
{
    public Mage(string name) : base(name, 80, 25)
    {

    }

    public override void ShowStatus()
    {
        Debug.Log($"職業：魔法使い　名前：{Name}　HP：{HP}　攻撃力：{AttackPower}");
    }

    public void Spell()
    {
        Debug.Log($"{Name}は魔法を放った！　{AttackPower + 20}の魔法ダメージ！");
    }
}

class Archer : Character
{
    public Archer(string name) : base(name, 100, 20)
    {

    }

    public override void ShowStatus()
    {
        Debug.Log($"職業：魔法使い　名前：{Name}　HP：{HP}　攻撃力：{AttackPower}");
    }

    public void TriShot()
    {
        Debug.Log($"{Name}の三連撃ち！");
        for (int i = 0; i < 3; i++)
        {
            Debug.Log($"{i + 1}回目：{AttackPower / 3}のダメージ！");
        }
    }
}

// -----------
class Student
{
    public int ID { get; set; }
    public string Name { get; set; }
    private Dictionary<string, int> scores = new Dictionary<string, int>();

    public void AddScore(string subject, int score)
    {
        if (scores.ContainsKey(subject))
        {
            scores[subject] = score;
        }
        else
        {
            scores.Add(subject, score);
        }
    }
    public int GetScore(string subject)
    {
        if (scores.ContainsKey(subject))
        {
            return scores[subject];
        }
        else
        {
            Debug.Log(subject + "の点数が登録されていません");
            return -1;
        }
    }
    
    public void ShowAllScores()
    {
        Debug.Log($"学籍番号:{ID}, 氏名:{Name}");
        if (scores.Count == 0)
        {
            Debug.Log("成績なし");
            return;
        }

        foreach (KeyValuePair<string, int> pair in scores)
        {
            Debug.Log($"{pair.Key} : {pair.Value}点");
        }
    }
}

class ClassRoom
{
    private List<Student> students;
    public ClassRoom()
    {
        students = new List<Student>();
    }

    public void AddStudent(Student student)
    {
        students.Add(student);
    }
    public Student FindStudent(int id)
    {
        foreach (Student student in students)
        {
            if (student.ID == id)
            {
                return student;
            }
        }
        Debug.Log($"ID:{id} に該当する学生は見つかりません");
        return null;
    }
    public void ShowAllStudents()
    {
        Debug.Log($"在籍{students.Count}人");
        foreach (Student student in students)
        {
            student.ShowAllScores();
        }
    }
}

public class lesson : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Warrior sensi = new Warrior("センシ");
        Mage may = new Mage("メイ");
        Archer archer = new Archer("アーチャー");

        sensi.Attack();
        archer.TriShot();
        may.Attack();
        sensi.PowerStrike();
        may.Spell();
    }



    // Update is called once per frame
    void Update()
    {

    }



}




