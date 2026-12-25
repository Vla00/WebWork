using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Keyless]
public partial class QFinal
{
    [Column("Таб ном")]
    public int ТабНом { get; set; }

    [Column("ФИО")]
    [StringLength(767)]
    public string? Фио { get; set; }

    [Column("Нас_пункт")]
    [StringLength(255)]
    public string? НасПункт { get; set; }

    [StringLength(255)]
    public string? Адрес { get; set; }

    [Column("Способ выплаты")]
    [StringLength(255)]
    public string? СпособВыплаты { get; set; }

    [Column("Индекс выплаты")]
    [StringLength(255)]
    public string? ИндексВыплаты { get; set; }

    [StringLength(255)]
    public string? Счёт { get; set; }

    public int? Детей { get; set; }

    [Column("Сумма на выплату", TypeName = "money")]
    public decimal? СуммаНаВыплату { get; set; }

    [Column("Дата сверки")]
    [Precision(0)]
    public DateTime? ДатаСверки { get; set; }

    [Column("key_viplata")]
    public int KeyViplata { get; set; }

    [StringLength(1535)]
    public string? PersonKey { get; set; }

    [Column("ДубльФИО")]
    public int ДубльФио { get; set; }

    public int ДубльСчета { get; set; }

    [StringLength(16)]
    [Unicode(false)]
    public string ТипОшибки { get; set; } = null!;
}
