
  $("#sendBtn").click(function () {
          var prompt = $("#prompt").val().trim();

  if (prompt === "") {
      alert("Please type a question first.");
  return;
          }
  // Make sure the box is visible
  $("#responseBox").show();

  // Show "Thinking..." at the top
  $("#responseBox").prepend("<div class='alert alert-info thinking'>Thinking...</div>");

  $.ajax({
      type: "POST",
  url: "/Home/RTO_Information",
  data: {prompt: prompt },
  success: function (result) {

      // Remove the top thinking message
      $("#responseBox .thinking").first().remove();

  // Add new chat at the TOP
  $("#responseBox").prepend(`
  <div class='card p-3 mt-3'>
      <strong>You asked:</strong>
      <p>${prompt}</p>
      <hr />
      ${result.response}
  </div>
  `);

  // Clear textbox
  $("#prompt").val("");
              },
  error: function () {

      // Remove thinking message
      $("#responseBox .thinking").first().remove();

  // Show error at the TOP
  $("#responseBox").prepend(`
  <div class='alert alert-danger mt-3'>
      Error contacting AI service.
  </div>
  `);
              }
          });
  });
