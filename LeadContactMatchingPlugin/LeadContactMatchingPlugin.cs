using System;
using System.Linq;
using CrmEarlyBound;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Client;

namespace LeadContactMatchingPlugin
{
    public class LeadContactMatchingPlugin : IPlugin
    {
        private const int PostOperationStage = 40;

        IOrganizationService m_Service;
        OrganizationServiceContext m_Context;
        ITracingService m_TracingService;
        Lead m_Lead;
        Guid m_LeadId;
        string m_Email;

        public void Execute(IServiceProvider serviceProvider)
        {
            try
            {
                IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                m_TracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
                IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                m_Service = factory.CreateOrganizationService(context.UserId);
                m_Context = new OrganizationServiceContext(m_Service);

                // Edge case: missing/unexpected input. Only ever act on a Create of "lead" at
                // Post-Operation carrying a full Target entity — anything else means this step was
                // misregistered (wrong message/entity/stage) or invoked with input we don't
                // understand, so bail out quietly rather than risk acting on the wrong record.
                if (!string.Equals(context.MessageName, "Create", StringComparison.OrdinalIgnoreCase) ||
                    context.Stage != PostOperationStage ||
                    !context.InputParameters.Contains("Target") ||
                    !(context.InputParameters["Target"] is Entity targetEntity) ||
                    !string.Equals(targetEntity.LogicalName, Lead.EntityLogicalName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                m_Lead = targetEntity.ToEntity<Lead>();
                m_LeadId = context.PrimaryEntityId;
                // Edge case: whitespace-only differences ("test@x.com " vs "test@x.com") would
                // otherwise cause a missed match (duplicate Contact created) or a missed dedupe.
                m_Email = m_Lead.EMailAddress1?.Trim();

                if (!string.IsNullOrWhiteSpace(m_Email))
                {
                    FindOrCreateContactAndLinkToLead();
                }
                else
                {
                    // Edge case: empty email. Nothing to match a Contact on, so skip silently — this
                    // is an expected, valid state (email is optional on the Web2Lead intake form),
                    // not an error.
                    m_TracingService.Trace("Lead {0} has no email address; skipping Contact matching.", m_LeadId);
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                m_TracingService?.Trace("LeadContactMatchingPlugin failed: {0}", ex);
                throw new InvalidPluginExecutionException("Web2Lead: failed to link the new Lead to a Contact. See the plugin trace log for details.", ex);
            }
        }

        private void FindOrCreateContactAndLinkToLead()
        {
            Contact matchedContact;
            try
            {
                // Edge case: more than one Contact shares the same email. Deterministic tie-break —
                // take the earliest-created match rather than an arbitrary one — and trace the
                // ambiguity so it's visible without failing or silently guessing.
                var matches = (from c in m_Context.CreateQuery<Contact>()
                               where c.EMailAddress1 == m_Email
                               orderby c.CreatedOn
                               select c).ToList();

                if (matches.Count > 1)
                {
                    m_TracingService.Trace(
                        "Found {0} Contacts with email '{1}'; using the earliest-created match ({2}).",
                        matches.Count, m_Email, matches[0].Id);
                }

                matchedContact = matches.FirstOrDefault();
            }
            catch (Exception ex)
            {
                throw new Exception("Error fetching 'matchedContact'. Error is: " + ex.Message, ex);
            }

            Guid contactId;

            if (matchedContact == null)
            {
                try
                {
                    var newContact = new Contact
                    {
                        FirstName = m_Lead.FirstName,
                        LastName = m_Lead.LastName,
                        EMailAddress1 = m_Email
                    };
                    contactId = m_Service.Create(newContact);
                    m_TracingService.Trace("No Contact found with email '{0}'; created new Contact {1}.", m_Email, contactId);
                }
                catch (Exception ex)
                {
                    throw new Exception("Error creating 'newContact'. Error is: " + ex.Message, ex);
                }
            }
            else
            {
                contactId = matchedContact.Id;
            }

            try
            {
                m_Service.Update(new Lead
                {
                    Id = m_LeadId,
                    ParentContactId = new EntityReference(Contact.EntityLogicalName, contactId)
                });
            }
            catch (Exception ex)
            {
                throw new Exception("Error updating 'Lead.ParentContactId'. Error is: " + ex.Message, ex);
            }
        }
    }
}
