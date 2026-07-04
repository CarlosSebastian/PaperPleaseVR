using UnityEngine;
using TMPro;

[ExecuteAlways]
public class CalendarController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshPro monthText;
    [SerializeField] private TextMeshPro dayText;
    [SerializeField] private TextMeshPro yearText;

    [Header("Date Settings")]
    [SerializeField] private int startYear = 2026;
    [SerializeField] private int startMonth = 4; // Abril
    [SerializeField] private int startDay = 1;

    [Header("Calendar Value (Manual Override/Editor View)")]
    [SerializeField] private string month = "ABRIL";
    [SerializeField] private string day = "1";
    [SerializeField] private string year = "2026";

    private System.DateTime _currentDate;

    public System.DateTime CurrentDate
    {
        get
        {
            if (_currentDate == default(System.DateTime))
            {
                InitializeDate();
            }
            return _currentDate;
        }
        set
        {
            _currentDate = value;
            UpdateDateFromDateTime();
        }
    }

    private void InitializeDate()
    {
        if (startYear < 2000)
        {
            startYear = 2026;
        }
        if (startMonth < 1 || startMonth > 12)
        {
            startMonth = 4;
        }
        if (startDay < 1 || startDay > 31)
        {
            startDay = 1;
        }
        _currentDate = new System.DateTime(startYear, startMonth, startDay);
        UpdateDateFromDateTime();
    }

    private void Awake()
    {
        if (Application.isPlaying)
        {
            Debug.Log($"[CalendarController] Awake: _currentDate={_currentDate}, startYear={startYear}, yearText={(yearText != null ? yearText.name : "null")}");
            if (_currentDate == default(System.DateTime))
            {
                InitializeDate();
            }
            else
            {
                UpdateDateFromDateTime();
            }
        }
        else
        {
            UpdateCalendarUI();
        }
    }

    private void Start()
    {
        if (Application.isPlaying)
        {
            Debug.Log($"[CalendarController] Start: _currentDate={_currentDate}, year={year}, yearText.text={(yearText != null ? yearText.text : "null")}");
            if (_currentDate == default(System.DateTime))
            {
                InitializeDate();
            }
            else
            {
                UpdateDateFromDateTime();
            }
        }
        else
        {
            UpdateCalendarUI();
        }
    }

    private void OnValidate()
    {
        UpdateCalendarUI();
    }

    public void SetDate(string newMonth, string newDay, string newYear = "")
    {
        month = newMonth;
        day = newDay;
        if (!string.IsNullOrEmpty(newYear))
        {
            year = newYear;
        }
        UpdateCalendarUI();
    }

    public void AdvanceDay()
    {
        CurrentDate = CurrentDate.AddDays(1);
        Debug.Log($"[CalendarController] Fecha avanzada a: {CurrentDate.ToString("dd/MM/yyyy")}");
    }

    private void UpdateDateFromDateTime()
    {
        if (_currentDate == default(System.DateTime))
        {
            InitializeDate();
            return;
        }
        day = _currentDate.Day.ToString();
        month = _currentDate.ToString("MMMM", new System.Globalization.CultureInfo("es-ES")).ToUpper();
        year = _currentDate.Year.ToString();
        UpdateCalendarUI();
    }

    public void UpdateCalendarUI()
    {
        if (monthText != null)
        {
            monthText.text = string.IsNullOrEmpty(month) ? "" : month.ToUpper();
        }
        if (dayText != null)
        {
            dayText.text = day;
        }
        if (yearText != null)
        {
            yearText.text = year;
        }
    }
}
