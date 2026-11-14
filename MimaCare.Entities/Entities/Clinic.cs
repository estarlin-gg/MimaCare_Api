using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace MimaCare.Domain.Entities
{
    public class Clinic
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = default!;

        public string Email { get; set; } = default!;

        public string? Phone { get; set; }

        public string? Address { get; set; }

        public string? LogoUrl { get; set; }

        public bool IsActive { get; set; } = true;

        // Recordatorios de cita por WhatsApp.
        // Se envían "ReminderDaysBefore" días antes de la cita y el paciente
        // puede confirmar, cancelar o reprogramar desde el mismo mensaje.
        public bool ReminderEnabled { get; set; } = true;

        public int ReminderDaysBefore { get; set; } = 3;

        // Canal de WhatsApp propio de la clínica. Lo configura el Super:
        // el número y las credenciales viven por clínica (no hay un número
        // global de la plataforma). El token se guarda cifrado en la BD.
        public bool WhatsAppEnabled { get; set; }

        /// <summary>Número visible (formato internacional) que verá el paciente.</summary>
        public string? WhatsAppNumber { get; set; }

        /// <summary>Id del número en Meta (Phone Number ID).</summary>
        public string? WhatsAppPhoneNumberId { get; set; }

        /// <summary>Token de Meta cifrado con WhatsApp:TokenEncryptionKey.</summary>
        public string? WhatsAppAccessToken { get; set; }

        public DateTime? WhatsAppTokenUpdatedAt { get; set; }

        /// <summary>
        /// Plantilla aprobada en la WABA de la clínica. Si está vacía se usa la
        /// plantilla global (WhatsApp:TemplateName).
        /// </summary>
        public string? WhatsAppTemplateName { get; set; }

        public string? WhatsAppTemplateLanguage { get; set; }

        public DateTime? WhatsAppVerifiedAt { get; set; }

        public string? WhatsAppVerifiedName { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        // Subscription plan is always required (assigned on registration or seeded).
        public Guid? PlanId { get; set; }

        public SubscriptionPlan? Plan { get; set; }

        public ICollection<Branch> Branches { get; set; }
            = new List<Branch>();

        public ICollection<ApplicationUser> Users { get; set; }
            = new List<ApplicationUser>();

        public ICollection<Doctor> Doctors { get; set; }
            = new List<Doctor>();

        public ICollection<Patient> Patients { get; set; }
            = new List<Patient>();

        public ICollection<Appointment> Appointments { get; set; }
            = new List<Appointment>();

    }
}
