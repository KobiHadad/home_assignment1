var formContext;

// Registered on the Contact form's OnLoad event ("pass execution context as first parameter").
function onLoad(executionContext) {
    formContext = executionContext.getFormContext();
    console.log("[Contact.js] onLoad fired");
    showRelatedLeadSector();
}

// Looks up the related Leads' "Sector" (industrycode) and, if at least one exists, alerts the
// user with the sector of one chosen at random.
function showRelatedLeadSector() {
    // Edge case: form opened on a new, unsaved Contact — there's no record id yet, so there can't
    // be any related Leads to look up. Bail out quietly.
    var contactId = formContext.data.entity.getId();
    console.log("[Contact.js] contactId =", contactId);
    if (!contactId) {
        console.log("[Contact.js] no contactId (new/unsaved record) - skipping lookup");
        return;
    }
    contactId = contactId.replace(/[{}]/g, "");

    Xrm.WebApi.retrieveMultipleRecords(
        "lead",
        "?$select=industrycode&$filter=_parentcontactid_value eq " + contactId
    ).then(
        function (result) {
            console.log("[Contact.js] related leads found:", result.entities ? result.entities.length : 0);

            // Edge case: no related Leads. No error, no alert — this is a normal, expected state.
            if (!result.entities || result.entities.length === 0) {
                return;
            }

            var randomIndex = Math.floor(Math.random() * result.entities.length);
            var chosenLead = result.entities[randomIndex];
            console.log("[Contact.js] chosen lead index", randomIndex, "=", chosenLead);

            // Edge case: the chosen Lead has no Sector set (it's optional) — fall back to a
            // readable placeholder instead of showing "undefined" in the message.
            var sectorLabel = chosenLead["industrycode@OData.Community.Display.V1.FormattedValue"] || "לא צוין";
            console.log("[Contact.js] sectorLabel =", sectorLabel);

            alert("שים לב - לאיש קשר זה קיימת הפנייה מקושרת ממגזר " + sectorLabel);
        },
        function (error) {
            // A failed lookup shouldn't block the user from working with the form — log it and
            // move on rather than throwing an unhandled rejection or an intrusive error dialog.
            console.error("[Contact.js] showRelatedLeadSector: failed to retrieve related Leads.", error);
        }
    );
}
