using UnityEngine;

// ─────────────────────────────────────────────
//  DOCUMENTOS (clases serializables)
// ─────────────────────────────────────────────

[System.Serializable]
public class PassportData
{
    public string idNumber;
    public string firstName;
    public string lastName;
    public string nationality;
    public string birthDate;
    public string sex;
    public string expiryDate;
    public string issuingCity;
    public Sprite photo;
}

[System.Serializable]
public class IDCardData
{
    public string firstName;
    public string lastName;
    public string birthDate;
    public string height;
    public string weight;
    public Sprite photo;
}

[System.Serializable]
public class EntryPermitData
{
    [Tooltip("turismo / vacaciones / tránsito / residencia")]
    public string purpose;
    public string duration;
    public string expiryDate;
    public string applicantName;
    public string passportNumber;
}

[System.Serializable]
public class WorkPassData
{
    public string applicantName;
    public string profession;
    public string expiryDate;
}

/* ── DOCUMENTOS DESACTIVADOS (pendientes para futuras versiones) ──────────

[System.Serializable]
public class VaccinationCertData
{
    public string applicantName;
    public string birthDate;
    [Tooltip("Vacunas incluidas (ej: Polio, Sarampión)")]
    public string[] vaccines;
    public string issueDate;
    public string issuingDoctor;
}

[System.Serializable]
public class DiplomaticAuthData
{
    public string holderName;
    public string country;
    public string authNumber;
    public string issueDate;
    public string expiryDate;
    public string issuingMinistry;
}

[System.Serializable]
public class TravelPermitData
{
    public string applicantName;
    public string originCountry;
    public string destinationCountry;
    public string transitCondition;
    public string issueDate;
    public string expiryDate;
}

[System.Serializable]
public class BirthCertificateData
{
    public string childName;
    public string birthDate;
    public string birthPlace;
    public string fatherName;
    public string motherName;
    public string issuingAuthority;
}

[System.Serializable]
public class AsylumGrantData
{
    public string applicantName;
    public string originCountry;
    public string grantNumber;
    public string issueDate;
    public string expiryDate;
    public string issuingAuthority;
    public bool requiresInterrogation;
}

[System.Serializable]
public class FingerprintIDData
{
    public string applicantName;
    public string idNumber;
    [Tooltip("Textura de huellas dactilares")]
    public Sprite fingerprintSprite;
}

[System.Serializable]
public class DetainmentOrderData
{
    public string subjectName;
    public string orderNumber;
    public string issueDate;
    public string reason;
    public string issuingMinistry;
}

[System.Serializable]
public class VisitingCardData
{
    public string holderName;
    public string organization;
    public string purpose;
    public string eventDate;
}

──────────────────────────────────────────────────────────────────────── */

// ─────────────────────────────────────────────
//  NPC DATA — ScriptableObject principal
// ─────────────────────────────────────────────

[CreateAssetMenu(fileName = "NPCData", menuName = "IHC/NPC Data")]
public class NPCData : ScriptableObject
{
    [Header("Datos Personales")]
    public string firstName;
    public string lastName;
    public string nationality;
    public string birthDate;
    public Sprite photo;
    [Tooltip("Propósito declarado de visita: trabajo / turismo / residencia / diplomacia / asilo")]
    public string declaredPurpose;

    // ── DOCUMENTOS ───────────────────────────

    [Header("Pasaporte")]
    public bool hasPassport;
    [Tooltip("Si es true, el NPC lo tiene pero 'olvidó' entregarlo al inicio.")]
    public bool forgotPassport;
    public PassportData passport;

    [Header("DAI / ID Card")]
    public bool hasIDCard;
    [Tooltip("Si es true, el NPC lo tiene pero 'olvidó' entregarlo al inicio.")]
    public bool forgotIDCard;
    public IDCardData idCard;

    [Header("Permiso de Entrada")]
    public bool hasEntryPermit;
    [Tooltip("Si es true, el NPC lo tiene pero 'olvidó' entregarlo al inicio.")]
    public bool forgotEntryPermit;
    public EntryPermitData entryPermit;

    [Header("Permiso de Trabajo")]
    public bool hasWorkPass;
    [Tooltip("Si es true, el NPC lo tiene pero 'olvidó' entregarlo al inicio.")]
    public bool forgotWorkPass;
    public WorkPassData workPass;

    /* ── DOCUMENTOS DESACTIVADOS ──────────────────────────────────────

    [Header("Certificado de Vacunación")]
    public bool hasVaccinationCert;
    public VaccinationCertData vaccinationCert;

    [Header("Autorización Diplomática")]
    public bool hasDiplomaticAuth;
    public DiplomaticAuthData diplomaticAuth;

    [Header("Permiso de Viaje")]
    public bool hasTravelPermit;
    public TravelPermitData travelPermit;

    [Header("Certificado de Nacimiento")]
    public bool hasBirthCertificate;
    public BirthCertificateData birthCertificate;

    [Header("Cita de Asilo")]
    public bool hasAsylumGrant;
    public AsylumGrantData asylumGrant;

    [Header("ID de Huellas Dactilares")]
    public bool hasFingerprintID;
    public FingerprintIDData fingerprintID;

    [Header("Orden de Detención")]
    public bool hasDetainmentOrder;
    public DetainmentOrderData detainmentOrder;

    [Header("Tarjeta de Visita")]
    public bool hasVisitingCard;
    public VisitingCardData visitingCard;

    ──────────────────────────────────────────────────────────────── */

    // ── DECISIÓN ─────────────────────────────

    [Header("Decisión correcta")]
    public bool isPermitted;
    [Tooltip("Motivo de rechazo si isPermitted = false")]
    [TextArea(2, 4)]
    public string rejectionReason;

    [Header("Interrogación")]
    [Tooltip("Si es true y falta un documento, el NPC mentirá. Si es false, entregará el documento olvidado.")]
    public bool illegalImmigrant;
}
